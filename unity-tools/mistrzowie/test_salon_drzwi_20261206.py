"""Geometry regressions for the showroom's articulated, textured door surfaces."""
import unittest
from pathlib import Path
import sys

import numpy as np
sys.path.insert(0,str(Path(__file__).parent/'salon'))
import drzwi_salonu as d


class DoorPartitionTests(unittest.TestCase):
    def test_crossing_triangle_keeps_area_winding_and_texture_coordinates(self):
        # One triangle runs through both the aperture and its rear / front edges.
        xyz = np.array([[.91,.18,.22],[.91,.63,.49],[.91,.18,.75]])
        ix = np.array([[0,1,2]])
        part = d.Partition(xyz)
        left, moving = part.cut(ix, d.planes_for([(.31,.24),(.64,.24),(.64,.58),(.31,.58)],1,.2))
        self.assertGreater(len(left),0)
        self.assertGreater(len(moving),0)
        def vectors(points,indices):
            tri = points[indices]
            return np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
        faces = vectors(part.points,np.vstack((left,moving)))
        np.testing.assert_allclose(faces.sum(0),vectors(xyz,ix).sum(0),atol=1e-12)
        self.assertTrue((faces[:,0] >= -1e-12).all())
        # The authored UV at every point of this test face is an affine transform.
        uv = xyz[:,1:]*np.array([.6,1.3])+[.1,.05]
        np.testing.assert_allclose(part.attributes(uv,'TEXCOORD_0'),part.points[:,1:]*[.6,1.3]+[.1,.05],atol=1e-12)

    def test_l8_and_titan_have_front_and_rear_rows(self):
        self.assertEqual(len(d.PROFILES),11)
        self.assertEqual({k for k,v in d.PROFILES.items() if len(v)==2},{'l8_bx10011','titan_bx10015'})

    def test_tripo_hinge_is_measured_on_the_real_side_glass(self):
        j = dict(accessors=[],bufferViews=[],meshes=[])
        data = bytearray()
        side = [.29,.38,.49,.59,.68]
        y_top = [.65,.83,.92,.83,.64]
        xyz = np.array([[.89,y,z] for z,yt in zip(side,y_top) for y in (.52,yt)],dtype='<f4')
        ix = np.array([(2*i,2*i+1,2*i+2) for i in range(4)]+[(2*i+1,2*i+3,2*i+2) for i in range(4)],dtype='<u2')
        ap = d.append_acc(j,data,xyz,dict(type='VEC3',componentType=5126),34962)
        ai = d.append_acc(j,data,ix.reshape(-1,1),dict(type='SCALAR',componentType=5123),34963)
        mi = d.mesh(j,'side glass',[dict(attributes=dict(POSITION=ap),indices=ai)])
        parts = [(0,dict(name='Szyby | boczne i tylna',mesh=mi),np.eye(4))]
        profile = d.profile_from_panes(j,data,parts,np.zeros(3),np.ones(3),d.PROFILES['storm_bx10016'])
        points,hinge,_ = profile[0]
        self.assertAlmostEqual(hinge[0],.686,places=4)
        self.assertAlmostEqual(hinge[1],.52,places=4)
        self.assertGreater(max(y for z,y in points),.9)

    def test_source_format_for_external_textures_and_quantized_attributes(self):
        j = dict(accessors=[],bufferViews=[],buffers=[{}])
        data = bytearray()
        coords = np.array([[-32767,-200,640],[32767,1500,65],[0,0,0]],dtype='<i2')
        i = d.append_acc(j,data,coords,dict(type='VEC3',componentType=5122,normalized=True),34962)
        self.assertEqual(j['bufferViews'][0]['byteStride']%4,0)
        np.testing.assert_array_equal(coords,d.read_acc(j,data,i))
        j.update(scenes=[dict(nodes=[0])],nodes=[dict(mesh=0)],meshes=[dict(primitives=[dict(attributes={'POSITION':i})])],
                 images=[dict(uri='_tekstury/gt6_bx10007/texture.jpg')])
        d.compact(j,data)
        np.testing.assert_array_equal(coords,d.read_acc(j,j.pop('_bin'),0))
        self.assertEqual(j['images'][0]['uri'],'_tekstury/gt6_bx10007/texture.jpg')


if __name__ == '__main__':
    unittest.main()
