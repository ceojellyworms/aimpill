from pathlib import Path
import sys
sys.path.insert(0,str(Path('checks/modules').resolve()))
import numpy as np
x=np.fromfile('checks/track1.pcm',dtype='<i2').astype('float64')
for name,a,b in [('equip',.30,1.39),('inspect',13.14,13.63),('fire',1.68,1.784),('reload',2.50,5.15)]:
    y=x[int(a*44100):int(b*44100)]
    if name=='fire':
        tail=np.tile(y[-2250:],6)*np.exp(-np.arange(13500)/2700)
        y=np.r_[y,tail]
    y*=np.minimum(1,np.arange(len(y))/90)*np.minimum(1,np.arange(len(y))[::-1]/550)
    (y*(26000/np.max(abs(y)))).astype('<i2').tofile('assets/'+name+'.pcm')
