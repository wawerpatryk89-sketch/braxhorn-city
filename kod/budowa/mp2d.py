# punkty ciała na każdej klatce filmu: mp2d.py film wyjście.npz
import sys,cv2,numpy as np,mediapipe as mp
from mediapipe.tasks import python as P; from mediapipe.tasks.python import vision as V
f,o=sys.argv[1:3]; c=cv2.VideoCapture(f); fps=c.get(5); D=V.PoseLandmarker.create_from_options(V.PoseLandmarkerOptions(base_options=P.BaseOptions(model_asset_path='/home/claude/nagr/mp/heavy.task'),running_mode=V.RunningMode.VIDEO,min_pose_detection_confidence=.3,min_tracking_confidence=.3))
A=[];W=[];vi=[];k=0;ok,im=c.read(); fr=[]
while ok:
    h,w=im.shape[:2]; r=D.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB,data=cv2.cvtColor(im,cv2.COLOR_BGR2RGB)),int(k*1000/fps))
    if r.pose_landmarks: l=r.pose_landmarks[0]; A.append([[p.x*w,p.y*h] for p in l]); vi.append([p.visibility for p in l]); W.append([[p.x,p.y,p.z] for p in r.pose_world_landmarks[0]])
    else: A.append(np.full((33,2),np.nan)); vi.append(np.zeros(33)); W.append(np.full((33,3),np.nan))
    fr.append(im if k%15==0 else None); k+=1; ok,im=c.read()
np.savez(o,A=np.array(A),v=np.array(vi),W=np.array(W),fps=fps); A=np.array(A); print(f,fps,len(A),'brak',int(np.isnan(A[:,0,0]).sum()),'widoczność',np.round(np.array(vi).mean(0)[[11,12,13,14,15,16,23,24,25,26,27,28]],2))
K=[(11,13),(13,15),(12,14),(14,16),(11,12),(23,24),(11,23),(12,24),(23,25),(25,27),(24,26),(26,28),(27,31),(28,32),(7,8)]
T=[]
for i,im in enumerate(fr):
    if im is None or np.isnan(A[i,0,0]): continue
    for a,b in K: cv2.line(im,tuple(int(x) for x in A[i,a]),tuple(int(x) for x in A[i,b]),(0,140,255) if a%2 else (255,160,60),4)
    T.append(cv2.resize(im,(320,180)))
T=T[:10]; cv2.imwrite(o+'.jpg',np.hstack(T))
