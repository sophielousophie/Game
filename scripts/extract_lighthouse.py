"""Bake the supplied GLB geometry for Unity, excluding both sea/base planes."""
import json
import struct
from pathlib import Path
import numpy as np

root = Path(__file__).resolve().parents[1]
blob = (root / '3d_assets/lighthouse_on_cliff.glb').read_bytes()
length = struct.unpack_from('<I', blob, 12)[0]
doc = json.loads(blob[20:20 + length])
binary = blob[28 + length:]

def accessor(index):
    a = doc['accessors'][index]
    view = doc['bufferViews'][a['bufferView']]
    width = {'SCALAR': 1, 'VEC3': 3}[a['type']]
    dtype = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}[a['componentType']]
    return np.ndarray((a['count'], width), dtype=dtype, buffer=binary,
                      offset=view.get('byteOffset', 0) + a.get('byteOffset', 0),
                      strides=(view.get('byteStride', np.dtype(dtype).itemsize * width), np.dtype(dtype).itemsize)).copy()

parts = []
def visit(index, parent):
    node = doc['nodes'][index]
    matrix = parent @ np.array(node.get('matrix', np.eye(4).flatten(order='F').tolist())).reshape((4, 4), order='F')
    if 'mesh' in node and node['mesh'] not in (0, 1):
        for primitive in doc['meshes'][node['mesh']]['primitives']:
            p = accessor(primitive['attributes']['POSITION'])
            p = (matrix @ np.column_stack((p, np.ones(len(p)))).T).T[:, :3]
            p[:, 2] *= -1
            normal = accessor(primitive['attributes']['NORMAL']) @ np.linalg.inv(matrix[:3, :3])
            normal[:, 2] *= -1
            normal /= np.linalg.norm(normal, axis=1)[:, None]
            indices = accessor(primitive['indices']).reshape((-1, 3))[:, [0, 2, 1]]
            material = doc['materials'][primitive['material']]
            color = material['extensions']['KHR_materials_pbrSpecularGlossiness']['diffuseFactor']
            parts.append(dict(name=node['name'], vertices=p.flatten().tolist(), normals=normal.flatten().tolist(),
                              triangles=indices.flatten().tolist(), color=color))
    for child in node.get('children', []):
        visit(child, matrix)

for node in doc['scenes'][doc.get('scene', 0)]['nodes']:
    visit(node, np.eye(4))
folder = root / 'Assets/Art/Level2/Lighthouse'
folder.mkdir(parents=True, exist_ok=True)
(folder / 'LighthouseGeometry.json').write_text(json.dumps(dict(parts=parts), separators=(',', ':')))
(folder / 'Attribution.txt').write_text('Lighthouse on Cliff by eakka (https://sketchfab.com/simonederiu)\nCC BY 4.0: https://creativecommons.org/licenses/by/4.0/\nSource: https://sketchfab.com/3d-models/lighthouse-on-cliff-05b48fbb82f747c5842205521d073342\nModified: water and base planes removed; geometry converted for Unity.\n')
print(f'Exported {len(parts)} mesh parts; removed Plane_0 and Plane.001_0')
