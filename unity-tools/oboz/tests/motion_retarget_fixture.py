"""Small Blender math regression. Synthetic rigs are not visual approval.

blender --background --factory-startup --python-exit-code 1 --python <this file>
"""
import gzip
import math
from pathlib import Path
import struct
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile

from mathutils import Matrix, Quaternion, Vector
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'animacje/blender'))
import camp_motion as motion


def skeleton(size=1.,arm=1.):
    rows=[]
    def add(name,parent,xyz):
        local=Matrix.Translation(Vector(xyz))
        path=rows[parent]['path']+'/'+name if parent>=0 and rows[parent]['path'] else name
        if name=='Stage':path=''
        rows.append({'name':name,'parent':parent,'path':path,
                     'matrix':[local[r][c] for c in range(4) for r in range(4)]})
        return len(rows)-1
    stage=add('Stage',-1,(0,0,0))
    hips=add('mixamorigHips',stage,(0,size,0))
    spine=add('mixamorigSpine',hips,(0,.14*size,0))
    s1=add('mixamorigSpine1',spine,(0,.14*size,0))
    s2=add('mixamorigSpine2',s1,(0,.14*size,0))
    neck=add('mixamorigNeck',s2,(0,.12*size,0))
    add('mixamorigHead',neck,(0,.13*size,0))
    for hand,sign in [('Left',1),('Right',-1)]:
        prefix='mixamorig'+hand
        shoulder=add(prefix+'Shoulder',s2,(sign*.06*size,0,0))
        upper=add(prefix+'Arm',shoulder,(sign*.15*size,0,0))
        fore=add(prefix+'ForeArm',upper,(sign*.29*size*arm,0,0))
        wrist=add(prefix+'Hand',fore,(sign*.26*size*arm,0,0))
        for f,z in [('Thumb',.03),('Index',.02),('Middle',0),('Ring',-.02),('Pinky',-.04)]:
            p=wrist
            for j in range(1,5):p=add(prefix+'Hand'+f+str(j),p,(sign*.025*size,0,z*size if j==1 else 0))
        upper=add(prefix+'UpLeg',hips,(sign*.1*size,-.08*size,0))
        lower=add(prefix+'Leg',upper,(0,-.41*size,0))
        ankle=add(prefix+'Foot',lower,(0,-.41*size,0))
        add(prefix+'ToeBase',ankle,(0,-.04*size,.15*size))
    return rows


def write_source(path,rows):
    indices=[i for i,r in enumerate(rows) if r['name'].startswith('mixamorig')]
    data=bytearray(struct.pack('<4sii',b'BAP1',len(indices),3))
    for i in indices:
        value=rows[i]['path'].encode();data+=struct.pack('<i',len(value))+value
    data+=struct.pack('<3f',0,.5,1.)
    for f in range(3):
        for i in indices:
            r=rows[i];m=Matrix([r['matrix'][j::4] for j in range(4)])
            t,q,s=m.decompose()
            if r['name']=='mixamorigHips':t.y+=(0,.25,.35)[f]
            if r['name']=='mixamorigLeftArm':q=Quaternion((0,0,1),(.0,.35,.5)[f])
            if r['name']=='mixamorigLeftHandIndex1':q=Quaternion((0,1,0),(.0,.45,.7)[f])
            data+=struct.pack('<10f',*t,q.x,q.y,q.z,q.w,*s)
    path.write_bytes(gzip.compress(data,mtime=0))


with TemporaryDirectory(prefix='camp-motion-math-') as folder:
    root=Path(folder);source=skeleton();p=root/'source.bytes';write_source(p,source)
    take=motion.bap_take(source,p)
    checks=0
    for size,arm in [(1.,1.),(.88,1.15),(1.12,.9),(1.05,1.2),(.92,.95),(1.18,1.1),(.97,1.)]:
        rows=skeleton(size,arm);out=root/'target.bytes'
        out.write_bytes(motion.retarget(rows,take,'OBOZ_TEST',exercise=True))
        paths,times,frames=motion.read_bap(out)
        look={r['path']:r for r in rows}
        for index,path in enumerate(paths):
            row=look[path];rest=Matrix([row['matrix'][j::4] for j in range(4)]).decompose()
            for pose in frames:
                value=pose[index]
                if row['name']!='mixamorigHips':
                    assert (Vector(value[:3])-rest[0]).length<1e-5,'target bone length changed'
                assert (Vector(value[7:])-rest[2]).length<1e-5,'target scale changed'
        hip=next(i for i,p in enumerate(paths) if p.endswith('mixamorigHips'))
        assert abs(frames[-1][hip][1]-frames[0][hip][1]-.35*size)<1e-4,'climb/jump flattened'
        finger=next(i for i,p in enumerate(paths) if p.endswith('mixamorigLeftHandIndex1'))
        q0=Quaternion((frames[0][finger][6],*frames[0][finger][3:6]))
        q1=Quaternion((frames[-1][finger][6],*frames[-1][finger][3:6]))
        assert q0.rotation_difference(q1).angle>.6,'equipment grip lost'
        result=motion.inspect_clip(out,rows)
        assert result['body_arc_degrees']>20,'nonloop end collapsed to idle'
        checks+=1
    archive=Path(__file__).resolve().parents[1]/'trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip'
    with ZipFile(archive) as z:
        idle=root/motion.IDLE_FILE;data=z.read('Animacje/'+motion.IDLE_FILE)
        assert motion.hashlib.sha256(data).hexdigest()==motion.IDLE_SHA
        idle.write_bytes(data)
    take=motion.samples(idle,'CAMP_REST')
    rows=skeleton();out=root/'idle.bytes'
    out.write_bytes(motion.retarget(rows,take,'CAMP_REST'))
    result=motion.inspect_clip(out,rows)
    assert 3.99<result['duration']<4.01
    print('CAMP_MOTION_MATH PASS synthetic_rigs='+str(checks)+
          ' real_studio_idle_frames='+str(result['frames'])+
          ' real_studio_idle_body_arc='+str(result['body_arc_degrees'])+
          ' unity_sampled=false phone_verified=false')
