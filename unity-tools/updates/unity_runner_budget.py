"""Reserve CPU and RAM for the Actions runner while keeping swap usable by Unity."""
import os
from pathlib import Path
import subprocess
import sys
import time

GIB = 1 << 30
IMAGES = {'oboz': 'local/braxhorn-oboz:zip64', 'miasto': 'unityci/editor:ubuntu-6000.0.58f2-android-3'}


def budget(cores, memory, swap):
    ram = min(13, memory // GIB - 2)
    extra = swap // GIB - 2
    if ram < 6 or extra < 1:
        raise ValueError('Insufficient host RAM/swap after reserving 2 GiB of each')
    return max(1, min(3, cores - 1)), ram, ram + extra


def docker(*args):
    return subprocess.check_output(['docker', *args], text=True, timeout=15).strip()


def extend(workspace, image, ram, total):
    # The pinned builder has a RAM input but no independent swap setting.
    ids = docker('ps', '--quiet', '--no-trunc', '--filter', 'ancestor=' + image).split()
    fmt = '{{.Config.Image}} {{range .Mounts}}{{if eq .Destination "/github/workspace"}}{{.Source}}{{end}}{{end}}'
    for cid in ids:
        if docker('inspect', '--format', fmt, cid) != image + ' ' + workspace:
            continue
        # Docker accepts memory + swap here. On cgroup v2 these are separate ceilings.
        docker('update', '--memory', f'{ram}g', '--memory-swap', f'{total}g', cid)
        limits = docker('inspect', '--format', '{{.HostConfig.Memory}} {{.HostConfig.MemorySwap}}', cid)
        if limits != f'{ram*GIB} {total*GIB}':
            raise RuntimeError('Docker memory limits not confirmed')
        print(f'BRAX_RUNNER_APPLIED ram_gib={ram} swap_gib={total-ram}', flush=True)
        return True
    return False


def watch(image, ram, total):
    deadline = time.monotonic() + 300
    while time.monotonic() < deadline:
        try:
            if extend(os.environ['GITHUB_WORKSPACE'], image, ram, total):
                return
        except (OSError, subprocess.SubprocessError, RuntimeError) as exc:
            print('BRAX_RUNNER_RETRY ' + str(exc)[:240], flush=True)
        time.sleep(2)
    raise RuntimeError('No verified Unity container budget')


def arm(zone):
    docker('image', 'inspect', '--format', '{{.Id}}', IMAGES[zone])
    info = {line.split(':', 1)[0]: int(line.split()[1])*1024
            for line in Path('/proc/meminfo').read_text().splitlines()
            if line.startswith(('MemTotal:', 'SwapTotal:'))}
    cpus, ram, total = budget(len(os.sched_getaffinity(0)), info['MemTotal'], info['SwapTotal'])
    print(f'BRAX_RUNNER_PLAN cpus={cpus} ram_gib={ram} swap_gib={total-ram}')
    with open(os.environ['GITHUB_OUTPUT'], 'a') as output:
        print(f'cpus={cpus}\nram={ram}g', file=output)
    with (Path(os.environ['RUNNER_TEMP'])/'unity-budget.log').open('w') as log:
        keep = ('PATH', 'HOME', 'GITHUB_WORKSPACE', 'RUNNER_OS', 'GITHUB_ACTIONS', 'RUNNER_TRACKING_ID')
        subprocess.Popen([sys.executable, str(Path(__file__).resolve()), 'watch', zone, str(ram), str(total)],
                         stdin=subprocess.DEVNULL, stdout=log, stderr=log, start_new_session=True,
                         env={k: os.environ[k] for k in keep if k in os.environ})


if __name__ == '__main__':
    if os.getenv('GITHUB_ACTIONS') != 'true' or os.getenv('RUNNER_OS') != 'Linux':
        raise SystemExit('Linux Actions only')
    if sys.argv[1] == 'watch':
        watch(IMAGES[sys.argv[2]], int(sys.argv[3]), int(sys.argv[4]))
    else:
        arm(sys.argv[1])
