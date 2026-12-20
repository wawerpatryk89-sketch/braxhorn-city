"""Export surveyed rail centrelines and stop times to the Unity editor in world units."""
import math
import struct
import numpy as np
from shapely.geometry import LineString, Point
from meshkit import path_frames
from layout import K, METRO_TRACK_OFFSET, METRO_RAIL_Y, TRAM_TRACK_OFFSET, METRO_ROUTE_ORDER

# 25 fps Blender timeline, first arrival at the preceding end of the cycle.
TIMES = [(0,25),(158,178),(288,308),(373,393),(513,533),(575,625),
         (667,687),(807,827),(892,912),(1022,1042),(1175,1200)]


def survey(path, stations, subway):
    offset = METRO_TRACK_OFFSET if subway else TRAM_TRACK_OFFSET
    rail = LineString((path-path_frames(path)*offset)*K)
    if subway:
        stops = {s['id']: (s['x'],s['z']) for s in stations}
    else:
        stops = {i:(x,z) for i,x,z,axis in stations}
    distances = {}
    for key, pos in stops.items():
        p = Point(pos[0]*K,pos[1]*K)
        distances[key] = rail.project(p)
        if abs(rail.distance(p)-offset*K)>.02:
            raise ValueError('Unaligned platform '+key)
    if subway:
        ids = METRO_ROUTE_ORDER+METRO_ROUTE_ORDER[-2::-1]
        times = [(*t,distances[k],int(k[1:])) for k,t in zip(ids,TIMES)]
    else:
        start = distances['TR01']
        order = sorted(((d-start)%rail.length,k)for k,d in distances.items())
        times=[];t=0.
        for j,(d,k) in enumerate(order+[(rail.length,'TR01')]):
            if j:
                length=d-order[j-1][0]
                # Ease in and out over 1/5 of each section. Maximum 11 m/s.
                t+=14.+max(15.,math.ceil(length/(.8*11*K)))
            times.append((t,t+14 if j<len(order) else t,start+d,int(k[2:])))
    return rail,times


def export(directory, metro, tram, stations, platforms):
    for sub,poly,sites,name in [(True,metro,stations,'Metro'),(False,tram,platforms,'Volt')]:
        line,stops=survey(poly,sites,sub)
        points=np.asarray(line.coords)
        with (directory/('BraxRoute'+name+'.bytes')).open('wb') as f:
            f.write(struct.pack('<ifii',3,(METRO_RAIL_Y if sub else .003)*K,len(points),len(stops)))
            f.write(points.astype('<f4').tobytes())
            for a,b,d,ident in stops:
                f.write(struct.pack('<fffi',a,b,d,ident))
