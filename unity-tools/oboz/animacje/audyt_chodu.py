"""Measure the production BAP rigs in the same Z-reflected space as the Unity importer."""
from pathlib import Path
import sys
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'twarz'))
from podglad import postac


def measure(person, action):
    times = person.akcja(action)[1]
    bones = ('Hips', 'LeftArm', 'RightArm', 'LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase')
    frames = []
    for i in range(len(times)):
        world = person.swiat(person.lokal(action, i))
        frames.append([person.pozycja(world, bone) * [1, 1, -1] for bone in bones])
    hips, left_arm, right_arm, left, right, ltoe, rtoe = np.array(frames).transpose(1, 0, 2)
    progress = ((times - times[0]) / (times[-1] - times[0]))[:, None]
    travel = (hips[-1] - hips[0]) * [1, 0, 1]
    shoulder = (right_arm - left_arm) * [1, 0, 1]
    forward = np.cross(shoulder / np.linalg.norm(shoulder, axis=1)[:, None], [0, 1, 0]).mean(axis=0)
    forward /= np.linalg.norm(forward)
    toes = ((ltoe-left) + (rtoe-right)).mean(axis=0) * [1, 0, 1]
    toes /= np.linalg.norm(toes)
    angle = np.degrees(np.arccos(np.clip(forward @ toes, -1, 1)))
    offset = progress * travel
    core = hips - offset
    seam = np.linalg.norm((core[-1] - core[0]) * [1, 0, 1])
    speeds = []
    for foot in (left, right):
        planted = np.maximum(foot[:-1,1],foot[1:,1]) < foot[:,1].min()+.05
        velocity = np.diff(foot-offset, axis=0) / np.diff(times)[:,None]
        backwards = -velocity @ forward
        speeds.extend(backwards[planted & (backwards > .1) & (backwards < 12)])
    if len(speeds) < 4 or angle > 45 or seam > .001:
        raise ValueError(f'{action}: toe angle={angle:.2f} lateral seam={seam:.4f} valid stance samples={len(speeds)}')
    return (len(times), np.linalg.norm(travel), seam, angle, np.median(speeds))


if __name__ == '__main__':
    for name in ('BRAX', 'NYXA'):
        person = postac(name)
        for action in ('ADVENTURE_WALK', 'ENTRY_RUN'):
            n, drift, seam, angle, speed = measure(person, action)
            print(f'CAMP_GAIT {name} {action} samples={n} loop_travel_m={drift:.4f} corrected_seam_m={seam:.5f} '
                  f'toes_to_forward_deg={angle:.1f} stride_mps={speed:.2f}', flush=True)
