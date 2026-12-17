"""Temporary disk/swap resources for the hosted Obóz Android runner only."""
import os
from pathlib import Path
import shutil
import subprocess
import sys

GIB = 1024 ** 3
RESERVE_GIB = 28
MIN_SWAP_GIB = 12
MAX_SWAP_GIB = 32
SWAP = Path('/swapfile-oboz-ci')
# Same unused hosted-runner toolchains already reclaimed by the camp content job.
UNUSED_TOOLCHAINS = ('/opt/ghc', '/usr/local/.ghcup',
                     '/opt/hostedtoolcache/CodeQL', '/usr/share/swift')


def swap_plan(free_bytes):
    amount = min(MAX_SWAP_GIB, free_bytes // GIB - RESERVE_GIB)
    return amount if amount >= MIN_SWAP_GIB else 0


def active_swap():
    return str(SWAP) in {line.strip() for line in subprocess.check_output(
        ['swapon', '--show=NAME', '--noheadings'], text=True).splitlines()}


def report():
    subprocess.run(['free', '-h'], check=True)
    subprocess.run(['df', '-h', '/', os.environ['GITHUB_WORKSPACE']], check=True)
    subprocess.run(['swapon', '--show'], check=True)


def prepare():
    report()
    for folder in UNUSED_TOOLCHAINS:
        if Path(folder).is_dir():
            subprocess.run(['sudo', 'rm', '-rf', '--', folder], check=True)
    report()


def enable(review=False):
    if active_swap():
        report()
        return
    if SWAP.exists():
        raise RuntimeError('Unexpected inactive temporary camp swap file')
    free_bytes = min(shutil.disk_usage('/').free,
                     shutil.disk_usage(os.environ['GITHUB_WORKSPACE']).free)
    amount = swap_plan(free_bytes)
    if not amount:
        raise RuntimeError('Oboz: insufficient disk for 12 GiB swap and 28 GiB reserve')
    # The review still has to pull its container and record four videos.
    # Leave the extra free space on disk instead of filling it with swap.
    if review:
        amount = MIN_SWAP_GIB
    subprocess.run(['sudo', 'fallocate', '-l', f'{amount}G', str(SWAP)], check=True)
    subprocess.run(['sudo', 'chmod', '600', str(SWAP)], check=True)
    subprocess.run(['sudo', 'mkswap', str(SWAP)], check=True)
    subprocess.run(['sudo', 'swapon', str(SWAP)], check=True)
    print(f'BRAX_OBOZ_RESOURCE swap_gib={amount} reserve_gib={RESERVE_GIB}', flush=True)
    report()


def disable():
    report()
    # Capture real kernel OOM evidence, if available, instead of guessing from 137.
    kernel = subprocess.run(['sudo', 'dmesg', '--ctime'], text=True, capture_output=True)
    if kernel.returncode == 0:
        lines = [line for line in kernel.stdout.splitlines()
                 if any(term in line.lower() for term in ('oom-kill', 'out of memory', 'killed process'))]
        for line in lines[-20:]:
            print('BRAX_OBOZ_KERNEL ' + line, flush=True)
    if subprocess.run(['pgrep', '-x', 'Unity'], stdout=subprocess.DEVNULL).returncode == 0:
        print('::warning::Unity is still running; temporary swap preserved')
        return
    if active_swap():
        if subprocess.run(['sudo', 'swapoff', str(SWAP)]).returncode != 0:
            print('::warning::Camp swap could not be deactivated; active file preserved')
            return
    if SWAP.exists():
        subprocess.run(['sudo', 'rm', '-f', '--', str(SWAP)], check=True)
    report()


if __name__ == '__main__':
    if os.environ.get('GITHUB_ACTIONS') != 'true' or os.environ.get('RUNNER_OS') != 'Linux':
        raise SystemExit('Camp resource changes are restricted to the Linux Actions runner')
    commands = {'prepare': prepare, 'enable': enable, 'review': lambda: enable(review=True), 'disable': disable}
    commands[sys.argv[1]]()
