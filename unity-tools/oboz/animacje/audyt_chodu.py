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
    # The trailing shoe points backwards in the air during a sprint. Measure
    # both shoes at support, where their orientation indicates travel.
    toes = sum((toe-foot)[foot[:,1] <= foot[:,1].min()+.05].mean(axis=0)
               for foot,toe in ((left,ltoe),(right,rtoe))) * [1, 0, 1]
    if np.linalg.norm(toes) < .01:
        raise ValueError(f'{action}: no stable planted toe axis')
    toes /= np.linalg.norm(toes)
    angle = np.degrees(np.arccos(np.clip(forward @ toes, -1, 1)))
    offset = progress * travel
    core = hips - offset
    seam = np.linalg.norm((core[-1] - core[0]) * [1, 0, 1])
    speeds = []
    support_axes = []
    for foot in (left, right):
        planted = np.maximum(foot[:-1,1],foot[1:,1]) < foot[:,1].min()+.05
        velocity = np.diff(foot-offset, axis=0) / np.diff(times)[:,None]
        # Infer the direction of travel independently from each ankle during support.
        # Toe orientation can differ from this axis even when the runner moves forward.
        planar = -velocity * [1, 0, 1]
        magnitude = np.linalg.norm(planar, axis=1)
        support = planted & (magnitude > .3) & (magnitude < 12)
        if support.sum() < 2:
            raise ValueError(f'{action}: too few foot contacts for heading')
        support_axes.append(np.median(planar[support], axis=0))
        backwards = -velocity @ forward
        speeds.extend(backwards[planted & (backwards > .1) & (backwards < 12)])
    support_axes = np.array(support_axes)
    lengths = np.linalg.norm(support_axes, axis=1)
    if np.min(lengths) < .1:
        raise ValueError(f'{action}: insufficient travel during foot contact')
    support_axes /= lengths[:, None]
    support_angles = np.degrees(np.arccos(np.clip(support_axes @ forward, -1, 1)))
    if np.max(support_angles) >= 45:
        raise ValueError(f'{action}: foot trajectory points away from rig heading: {support_angles}')
    if len(speeds) < 4 or angle > 45 or seam > .001:
        raise ValueError(f'{action}: toe angle={angle:.2f} lateral seam={seam:.4f} valid stance samples={len(speeds)}')
    # The historical prefab parent is yawed -90 degrees. A character walking along
    # local +X in that parent would face the actor's forward vector. Measure the
    # actual displacement of the planted ankles independently of toe orientation.
    old_forward = np.array([1., 0., 0.])
    grid = np.linspace(times[0], times[-1], 49)
    estimated_axes = []
    for foot in (left, right):
        sampled = np.column_stack([np.interp(grid, times, col) for col in foot.T])
        in_contact = np.maximum(sampled[:-1,1], sampled[1:,1]) <= sampled[:,1].min()+.05
        v = -(np.diff(sampled, axis=0)-travel/48) * [1,0,1] / (grid[1]-grid[0])
        speed = np.linalg.norm(v, axis=1)
        usable = in_contact & (speed>=.3) & (speed<=12)
        if usable.sum() < 2:
            raise ValueError(f'{action}: missing foot contacts in the 48-interval calibration')
        axis = np.median(v[usable], axis=0)
        estimated_axes.append(axis/np.linalg.norm(axis))
    def degrees(a,b):
        return np.degrees(np.arccos(np.clip(np.dot(a,b),-1,1)))
    axis_l, axis_r = estimated_axes
    if degrees(axis_l, axis_r)>=30 or max(degrees(axis_l,forward),degrees(axis_r,forward))>=35:
        raise ValueError(f'{action}: calibration lacks bilateral agreement')
    grade = axis_l + axis_r
    grade /= np.linalg.norm(grade)
    legacy = max(degrees(old_forward,axis) for axis in support_axes)
    corrected = max(degrees(grade,axis) for axis in support_axes)
    if corrected >= 15:
        raise ValueError(f'{action}: adjusted rig still diverges from the foot trajectory by {corrected:.1f} degrees')
    return (len(times), np.linalg.norm(travel), seam, angle, np.median(speeds), support_angles, legacy, corrected)


def load_motions(person):
    directory = Path(person.kat)
    folder = directory.parents[2] / "CampMotion" / directory.name
    for name in ("REST", "GUARD", "WALK", "RUN"):
        action = "CAMP_" + name
        paths, times, values = person.akcja(action, folder / (action + ".bytes"))
        if not set(paths).issubset(person.po_sciezce) or not np.isfinite(values).all():
            raise ValueError(f'{action}: invalid path or value')
        if np.any(np.diff(times) <= 0) or not np.isfinite(times).all():
            raise ValueError(f'{action}: invalid time samples')
        first = np.array(person.swiat(person.lokal(action,0)))
        last = np.array(person.swiat(person.lokal(action,len(times)-1)))
        if np.max(np.abs(first-last)) > .0001:
            raise ValueError(f'{action}: discontinuous loop')


def measure_stance(person, action):
    times = person.akcja(action)[1]
    bones = ('LeftFoot','RightFoot','Hips','Head')
    poses = []
    for frame in range(len(times)):
        world = person.swiat(person.lokal(action, frame))
        poses.append([person.pozycja(world,bone) for bone in bones])
    poses = np.array(poses)
    drift = np.linalg.norm(np.ptp(poses[:,:2],axis=0),axis=1).max()
    lift = np.ptp(poses[:,:2,1],axis=0)
    if action == "CAMP_REST" and drift > .035:
        raise ValueError(f'{action}: foot travel exceeds 35 mm: {drift}')
    if action == "CAMP_GUARD" and min(lift) < .01:
        raise ValueError(f'{action}: missing weight transfer: {lift}')
    return times[-1], drift, lift


if __name__ == '__main__':
    sys.path.insert(0,str(Path(__file__).resolve().parent/'blender'))
    from camp_motion import participants, inspect_clip, EXERCISES, PAD_MOTIONS
    for name in participants():
        person = postac(name)
        load_motions(person)
        folder = Path(person.kat).parents[2] / 'CampMotion' / name
        for action in ('CAMP_REST','CAMP_GUARD','CAMP_WALK','CAMP_RUN',
                       *('OBOZ_'+exercise for exercise in EXERCISES), *PAD_MOTIONS):
            result = inspect_clip(folder/(action+'.bytes'), person.nodes)
            print(f'CAMP_BODY {name} {action} samples={result["frames"]} '
                  f'body_arc_degrees={result["body_arc_degrees"]}', flush=True)
        for action in ('CAMP_REST', 'CAMP_GUARD'):
            duration, travel, lift = measure_stance(person, action)
            print(f'{action} {name} duration={duration:.3f} foot_travel_m={travel:.3f} '
                  f'left_lift_m={lift[0]:.3f} right_lift_m={lift[1]:.3f}', flush=True)
        for action in ('CAMP_WALK', 'CAMP_RUN'):
            n, drift, seam, angle, speed, axes, legacy, corrected = measure(person, action)
            print(f'CAMP_GAIT {name} {action} samples={n} loop_travel_m={drift:.4f} corrected_seam_m={seam:.5f} '
                  f'toes_to_forward_deg={angle:.1f} stride_mps={speed:.2f} '
                  f'left_stance_deg={axes[0]:.1f} right_stance_deg={axes[1]:.1f} '
                  f'prefab_only_stance_error_deg={legacy:.1f} calibrated_stance_error_deg={corrected:.1f}', flush=True)
