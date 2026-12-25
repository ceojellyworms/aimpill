from pathlib import Path
import sys,subprocess,csv
for t in ('media','modules'):sys.path.insert(0,str(Path('checks',t).resolve()))
import numpy as np, cv2, imageio_ffmpeg
ff=imageio_ffmpeg.get_ffmpeg_exe()
cv2.setNumThreads(3)
files=['7468826392948509958','d262fccc-465a-2da6-74ac-049ef3b3f759_default_universal','katana']
for i,f in enumerate(files):
    p=str(Path.home()/'Downloads'/(f+'.mp4'))
    cap=cv2.VideoCapture(p)
    fps=cap.get(cv2.CAP_PROP_FPS)
    print(f,fps,[int(cap.get(v)) for v in [3,4,7]],flush=True)
    raw=subprocess.run([ff,'-v','error','-i',p,'-vn','-ar','44100','-ac','1','-f','s16le','-'],capture_output=True).stdout
    Path(f'checks/track{i}.pcm').write_bytes(raw)
    pcm=np.frombuffer(raw,'<i2').astype('float32')/32768
    snaps=[];prev=None;sample=0
    with open(f'checks/frames{i}.csv','w',newline='')as out:
        wr=csv.writer(out);wr.writerow(['frame','sec','pixel_delta','flowX','flowY','speed90','rms','peak'])
        while True:
            ok,frame=cap.read()
            if not ok:break
            small=cv2.resize(frame,(288,162))
            gray=cv2.cvtColor(small,cv2.COLOR_BGR2GRAY)
            if prev is None:prev=gray
            flow=cv2.calcOpticalFlowFarneback(prev,gray,None,.5,2,13,2,5,1.15,0)
            mag=np.linalg.norm(flow,axis=2);v=flow[mag>.75];v=v.mean(axis=0) if len(v)>1 else [0,0]
            clip=pcm[round(sample*44100/fps):round((sample+1)*44100/fps)]
            values=[sample/fps,cv2.absdiff(gray,prev).mean(),*v,np.percentile(mag,90),np.sqrt(np.mean(clip**2)) if len(clip) else 0,np.max(abs(clip)) if len(clip) else 0]
            wr.writerow([sample]+[round(float(x),5)for x in values])
            if sample%max(1,round(fps*.5))==0:
                thumb=cv2.resize(frame,(208,117))
                cv2.putText(thumb,str(round(sample/fps,2)),(5,15),0,.46,(20,255,255),1,cv2.LINE_AA)
                snaps.append(thumb)
            sample+=1;prev=gray
    for page in range(0,len(snaps),48):
        block=snaps[page:page+48]
        while len(block)%6:block.append(np.zeros_like(block[0]))
        cv2.imwrite(f'checks/film{i}_{page//48}.jpg',np.vstack([np.hstack(block[n:n+6])for n in range(0,len(block),6)]))
    print(sample,len(pcm)/44100,flush=True)
    cap.release()
