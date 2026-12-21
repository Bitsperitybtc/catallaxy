"""Cancel on the illustrated map, re-open the same save twice with XTest."""
import argparse
import re
import tempfile
import time
from pathlib import Path
from fenster import Window,ephemeral,read_world

def journey(root,out):
    with Window(root,out,"Hinfahrt",ephemeral(),"--hero","Sera","--door-log","--key-check") as win:
        stops=[]
        for i,stage in enumerate([1,5],1):
            offset=len(win.log.read_text())
            win.key("Return")
            start=time.monotonic()
            while f"ARRIVING {stage} /" not in win.log.read_text()[offset:]:
                assert time.monotonic()-start<45 and win.app.poll() is None
                time.sleep(.006)
            if i==1:win.key("Escape")
            else:win.click(157,717)
            win.wait("CATALLAXY_MENU_READY",i+1,timeout=44)
            log=win.log.read_text()[offset:]
            assert "CLIENT_JOIN" not in log and log.count("LOCAL_WORLD_DONE exit=0")==1,log[-600:]
            steps=re.findall(r"^ARRIVING (\d+) / (\d+)",log,re.M)
            assert stage<=int(steps[-1][0])<int(steps[-1][1])
            stops.append("/".join(steps[-1]))
        win.key("Return")
        win.wait("ARRIVED Sera",timeout=68)
        win.settings()
        win.wait("KEY_LAYER Menu")
        win.shot("NachAbbruch")
        win.click(830,632)
        win.wait("CATALLAXY_MENU_READY",4)
        first=read_world(root)
        assert len(first["Heroes"])==1
        win.key("Return")
        win.wait("ARRIVED Sera",2,timeout=68)
        win.settings()
        win.wait("KEY_LAYER Menu",2)
        win.click(830,632)
        win.wait("CATALLAXY_MENU_READY",5)
        after=read_world(root)
        assert first["Heroes"].keys()==after["Heroes"].keys() and after["Tick"]>first["Tick"]
        win.done()
        log=win.log.read_text()
        done=sum(a==b for a,b in re.findall(r"^ARRIVING (\d+) / (\d+)",log,re.M))
        assert done==2 and log.count("LOCAL_WORLD_DONE exit=0")==4
        print(f"ARRIVAL_OK cancel={','.join(stops)} journeys={done} heroes=1 hosts=4",flush=True)

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-anreise-") as work:
        journey(Path(work),folder)
