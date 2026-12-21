"""Play the region from the menu using the keyboard and mouse on a private display."""
import argparse
import math
import re
import tempfile
import time
from pathlib import Path
from fenster import Window,ephemeral,read_world

class Walk(Window):
    def events(self):
        return self.log.read_text(errors="replace")

    def until(self,after,pattern,seconds=12):
        start=time.monotonic()
        while time.monotonic()-start<seconds:
            text=self.events()[after:]
            match=re.search(pattern,text)
            if match:return match
            if self.app.poll() is not None or "ERROR:" in text:break
            time.sleep(.041)
        self.shot("Stop")
        raise AssertionError(f"Signal fehlt {pattern} nach {after}")

    def here(self):
        xy=re.findall(r"STEP \d+ sim=\d+ id=\d+ x=<([.\d-]+), ([.\d-]+)>",self.events()[-15000:])
        return tuple(map(float,xy[-1]))

    def point(self,x,z):
        px,pz=self.here()
        scale=810/23
        sx=round(720+(x-px)*scale)
        sy=round(405+((z-pz)*math.sin(.727)+1.09*math.cos(.727))*scale)
        assert 6<sx<1430 and 5<sy<801,(px,pz,x,z,sx,sy)
        return sx,sy

    def go(self,x,z,wait=True):
        click=self.point(x,z)
        print(f"Gehe nach {x}, {z} über {click}",flush=True)
        at=len(self.events())
        self.click(*click,3)
        self.until(at,"MOUSE_WALK follow=False",8)
        if wait:
            self.until(at,"MOUSE_ARRIVAL",13)
            time.sleep(.46)
            assert math.dist((x,z),self.here())<.78,(x,z,self.here())
        return at

    def touch(self,name):
        label=f"LAKE_AT {name} "
        at=len(self.events())
        self.until(at,label,5)
        hit=re.findall(label+r"(\d+) (\d+)",self.events()[at:])[-1]
        print("Berühre",name,hit,flush=True)
        at=len(self.events())
        self.click(*map(int,hit),3)
        self.until(at,"MOUSE_WATER "+name,4)
        self.until(at,"LAKE_TOUCH "+name)
        return at

def north(win):
    win.key("Return")
    win.wait("CLIENT_READY Liora",timeout=64)
    win.until(0,r"STEP (?:[3-9]\d|\d{3,}) sim",22)
    time.sleep(.49)
    for x,z in [(0,-11),(0,-24),(0,-36),(3,-48),(5,-60),(3,-72),(7,-82)]:
        win.go(x,z)
    win.shot("Zulauf")
    at=win.touch("Descend")
    win.until(at,"below=1")
    win.until(len(win.events()),"LAKE_AT Leave",10)
    time.sleep(.56)
    win.shot("Abstieg")

def garden(win):
    win.key("m")
    win.wait("KEY_LAYER Map")
    win.shot("Wasserkarte")
    win.key("m")
    time.sleep(.36)
    win.go(-3,-259)
    win.go(-5.3,-267)
    at=win.touch("Chime")
    win.until(at,r"Chime=[1-9]|Chime = [1-9]")
    time.sleep(1.59)
    win.shot("Klang")
    win.go(-16,-276)
    win.go(-25,-279)
    win.go(-29,-283)
    at=win.touch("Paper")
    win.until(at,"fold=True")
    time.sleep(.6)
    win.shot("Fisch")

def chambers(win):
    # Return to the first bell from the small cove. The bridge was
    # raised before saving, so the first crossing tests its persistence.
    for step in [(-27,-281),(-16,-275),(-3,-276),(0,-287),(0,-299),(0,-310),
                 (-14,-314),(-25,-319)]:
        win.go(*step)
    at=win.touch("Lotus")
    win.until(at,"Missed = [1-9]",6)
    win.shot("LeereSchale")
    # We are still standing next to the handle. Use the actual V binding.
    at=len(win.events())
    win.key("v")
    win.until(at,"LAKE_TOUCH Lotus")
    win.until(at,"Begin = [1-9]")
    win.go(-41.5,-332,False)
    win.until(at,"Beat = 1",5)
    win.go(-34,-331,False)
    win.until(at,"West = [1-9]",5)
    win.shot("Lilie")
    for step in [(-31,-343),(-20,-352),(-5,-355),(10,-353),(24,-351),(30,-344),(31,-339)]:
        win.go(*step)
    at=win.touch("Porcelain")
    match=win.until(at,"Begin = [1-9]")
    win.go(37,-335,False)
    win.until(at+match.end(),"Beat = 1",5)
    win.go(29,-335,False)
    win.until(at,"East = [1-9]",5)
    win.shot("Porzellan")
    for step in [(29,-345),(24,-351),(10,-353),(0,-355),(0,-367),(0,-374)]:
        win.go(*step)
    win.shot("Seil")

def roll(point,angle,radius):
    x,z=point
    # Positional cue for the furrow. Iria faces the caller at the rope.
    a=math.atan2(z+391,x)+angle
    return radius*math.cos(a),-391+radius*math.sin(a)

def battle(win):
    at=win.touch("Rope")
    for turn in range(10):
        event=win.until(at,", (Fin|Clear), ",11)
        if event[1]=="Clear":break
        # Ignore the previous open gills before this new approach.
        at+=event.end()
        print("Welle",turn,win.here(),flush=True)
        origin=win.here()
        goal=roll(origin,1.26,9.12)
        # Sidestep before the dive, stay outside the inner ring.
        win.go(*goal,False)
        if turn==0:win.shot("Finne")
        win.until(at,", Ebb, ",8)
        if turn==0:win.shot("Rueckstrom")
        event=win.until(at,", Gills, ",9)
        time.sleep(.29)
        hit=roll(origin,math.pi-1.30 if turn%2 else 1.12,3.61)
        x,y=win.point(*hit)
        at=len(win.events())
        win.click(x,y-34,3)
        win.until(at,"MOUSE_WALK follow=True",3)
        if turn==0:win.shot("Kiemen")
    else:raise AssertionError("Die zweite Glocke antwortet nicht")
    win.until(at,"bell=True",5)
    win.shot("Echo")
    time.sleep(1.34)
    for z in [-396,-407]:
        if win.here()[1]>z+2:win.go(0,z)
    at=win.touch("Spill")
    win.until(at,"below=0",6)
    win.until(len(win.events()),"LAKE_AT Wheel",10)
    time.sleep(.73)
    win.shot("Muehle")

def check(root,folder,quick):
    with Walk(root,folder,"See",ephemeral(),"--hero","Liora","--alone","--key-check","--trace-orders") as win:
        north(win)
        garden(win)
        win.back(2)
        world=read_world(root)
        data,=world["Heroes"].values()
        print("SPIELSTAND",data["Position"],world.get("Water"),data.get("Memories"),flush=True)
        assert world["Water"]["Chime"]>0
        assert "Der erste Papierfisch" in data["Memories"]
        win.key("Return")
        win.wait("CLIENT_READY Liora",2,timeout=64)
        win.until(win.events().rfind("CLIENT_READY"),"fold=True")
        win.until(len(win.events()),"LAKE_AT Paper")
        win.until(len(win.events()),"LAKE_AT Paper")
        win.shot("Wiederkehr")
        assert math.dist((data["Position"]["X"],data["Position"]["Y"]),win.here())<.2
        if not quick:
            chambers(win)
            battle(win)
        win.back(3)
        if not quick:
            saved=read_world(root)
            hero,=saved["Heroes"].values()
            assert "Die zweite Glocke" in hero["Memories"] and "Glockenkarpfen" in hero["Memories"]
            assert not saved.get("Water")
            assert hero["Bag"]["Items"]["Bell"]["Count"]==1 and hero["Bag"]["Items"]["Bell"]["PearlAt"]==1
            print("HEIMKEHR",hero["Position"],hero["Experience"],hero["Memories"],hero["Bag"],flush=True)
            at=len(win.events())
            win.key("Return")
            win.wait("CLIENT_READY Liora",3,timeout=64)
            win.until(at,"fold=True bell=True",16)
            win.until(len(win.events()),"LAKE_AT Wheel",18)
            win.until(len(win.events()),"LAKE_AT Wheel",12)
            win.shot("NachDerReise")
            at=len(win.events())
            win.key("v")
            win.until(at,"LAKE_TOUCH Wheel",7)
            win.until(at,"below=1",12)
            win.until(len(win.events()),"LAKE_AT Leave",10)
            win.shot("KurzerWeg")
            at=win.touch("Leave")
            win.until(at,"below=0",8)
            win.until(len(win.events()),"LAKE_AT Descend",10)
            win.back(4)
            last,=read_world(root)["Heroes"].values()
            assert last["Bag"]==hero["Bag"] and last["Memories"]==hero["Memories"]
            assert math.dist((last["Position"]["X"],last["Position"]["Y"]),(8,-91))<.28
            print("ABKUERZUNG",last["Position"],flush=True)
        win.done()
        print("LAKE_WINDOW_OK")

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--garden",action="store_true",help="Nach dem Neustart beim Papierfisch enden")
    args=cli.parse_args()
    folder=args.out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-see-") as work:
        check(Path(work),folder,args.garden)
