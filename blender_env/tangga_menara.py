import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _env_common as env


COUNT = 12
TREAD = .32
RUN = COUNT*TREAD
RISE = env.FLOOR_TO_FLOOR/2
STEP = RISE/COUNT
LAND = 2.8
HALF = LAND/2
MID = RUN+HALF
WIDTH = 2.60


def rail(part, label, center, length, swap, rise=0):
    x,y,z = center
    for dz, thick, height, kind in ((.40,.144,.80,env.WALL),
                                     (.815,.17,.09,env.TRIM),(.91,.196,.10,env.TRIM)):
        part.box((x,y,z+dz),(length,thick,height),kind,.012,swap,rise)
    env.collider("Pagar_"+label,(x,y,z+.48),(length,.20,.96),swap=swap,rise=rise)


def post(part, x, y, z):
    for dz, size, height in ((.12,.20,.24),(.59,.18,.70),(.96,.20,.13),(1.05,.18,.05)):
        part.box((x,y,z+dz),(size,size,height),env.TRIM,.011)


def flight(part, lower):
    label = "Bawah" if lower else "Atas"
    def pos(s, offset, z):
        return (offset,s,z) if lower else (HALF+s,MID+offset,RISE+z)
    for i in range(COUNT):
        s, top = (i+.5)*TREAD, (i+1)*STEP
        base = top-.30 if i or not lower else 0
        underside = top-.06
        part.box(pos(s,0,(base+underside)/2),(TREAD,WIDTH-.024,underside-base),
                 env.WALL,.011,lower)
        part.box(pos(s-.017,0,top-.04),(TREAD+.034,WIDTH,.08),env.FLOOR,.012,lower)
    # Clipped stringer at the foot keeps the first flight above ground.
    for side in (-1,1):
        offset = side*1.165
        start = .64 if lower else 0
        delta = start*STEP/TREAD
        part.box(pos((RUN+start)/2,offset,(RISE+delta)/2-.21),
                 (RUN-start,.24,.36),env.TRIM,.014,lower,RISE-delta)
        rail(part,label+str(side),pos(RUN/2,side*HALF,RISE/2),RUN,lower,RISE)
        for i in (0,6,12):
            if not lower and i == 0 and side == -1:
                continue
            post(part,*pos(i*TREAD,side*HALF,i*STEP))
    env.collider("Ramp_"+label,pos(RUN/2,0,RISE/2-.075),
                 (RUN,WIDTH,.15),swap=lower,rise=RISE)


def generate():
    part = env.Parts("TanggaMenara")
    flight(part,True)
    flight(part,False)
    for name,x,z,w,rows in (("Tengah",0,RISE,LAND,4),
                            ("Atas",HALF+RUN+.60,2*RISE,1.20,2)):
        env.tiles(part,(x,MID,z),w,LAND,rows)
        env.collider("Bordes_"+name,(x,MID,z-env.FLOOR_THICKNESS/2),
                     (w,LAND,env.FLOOR_THICKNESS))
    for x in (-1.03,1.03):
        for y in (MID-1.03,MID+1.03):
            for low,high,size in ((0,.20,.66),(.20,.35,.55),(.35,1.8,.46),
                                  (1.8,1.96,.57),(1.96,2.1,.68)):
                part.box((x,y,(low+high)/2),(size,size,high-low),env.TRIM,.026)
            env.collider(f"Kolom_{x}_{y:.2f}",(x,y,1.05),(.55,.55,2.1))
    rail(part,"Barat",(-HALF,MID,RISE),LAND,True)
    rail(part,"Utara",(0,MID+HALF,RISE),LAND,False)
    post(part,-HALF,MID+HALF,RISE)
    for side in (-1,1):
        rail(part,"Ujung"+str(side),(HALF+RUN+.6,MID+side*HALF,2*RISE),1.2,False)
        post(part,HALF+RUN+1.1,MID+side*HALF,2*RISE)
    part.finish()


def main():
    return env.build("tangga_menara", generate, (8,-12,8))


if __name__ == "__main__":
    main()
