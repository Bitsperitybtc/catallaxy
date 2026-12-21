"""Check the scripted trials, including isolation from interactive measurements."""
import collections
import copy
import json
from pathlib import Path
import tempfile
import sys

from bedienung import identify, render, reading


def verify(folder):
    selected, reject=identify(folder,True)
    assert not reject,reject
    assert [s for s,_ in selected]==[1,2,3,4]
    strokes=[s for _,runs in selected for r in runs.values() for s in r["Timing"]]
    result=collections.Counter(s["Verdict"] for s in strokes)
    assert result=={"Pariert":102,"Zu früh":6,"Zu spät":6,"Keine Eingabe":6},result
    assert sum(s["Selection"] for s in strokes)==48
    for s in strokes:
        if s["Selection"]:assert s["Origin"]=="Placement"
        if s["Arrived"] is None:assert s["Verdict"]=="Keine Eingabe"
        else:
            assert s["Arrived"]-s["KeyFrame"]==1
            assert s["Started"]==s["Allowed"]
    assert len([s for s in strokes if s["Impact"]==s["Started"]])==6
    auto=render(folder,True)
    assert "1 von 8" in auto and auto.count("richtig")==3 and auto.count("falsch")==2 and "außerhalb" in auto
    assert render(folder,False).count("0 von 8")==2
    assert auto==(folder/"Bericht.md").read_text()
    with tempfile.TemporaryDirectory() as test:
        out=Path(test)
        # Repeated, interrupted and corrupt trials must not change the result.
        for i,d in enumerate(selected[0][1].values()):
            (out/f"{i}-guard-test.json").write_text(json.dumps(d))
        (out/"p-guard-test.json").write_text("{")
        (out/"x-guard-test.json").write_text(json.dumps(d))
        assert identify(out,True)[1]=={"Wiederholung":1,"unlesbar":1}
        for key,value in (("Changed",True),("Quality",0),("FocusLost",[17]),("Source","headless"),("Preview",None),("Preview",True),
                          ("VariantName","Reference"),("Build",{}),("Complete",False),("SeriesPosition",1.3)):
            changed=copy.deepcopy(d)
            changed[key]=value
            (out/f"{i}-guard-test.json").write_text(json.dumps(changed))
            (out/"x-guard-test.json").write_text(json.dumps(changed))
            assert not identify(out,True)[0],key
        answers=next(folder.rglob("*-passage-*.json"))
        orig=json.loads(answers.read_text())
        trial=out/"a-passage-test.json"
        trial.write_text(json.dumps(orig))
        assert "1 von 8" in "\n".join(reading(out,True))
        assert "0 von 8" in "\n".join(reading(out,False))
        for key,value in (("Comparable",False),("Source","headless"),("Playback","."*64),("Seat",0),("Choices",[])):
            changed={**orig,key:value}
            trial.write_text(json.dumps(changed))
            assert "0 von 8" in "\n".join(reading(out,True)),key
        assert not identify(out,False)[0]
    print("SERIES_OK scripts=4 rounds=12 strokes=120 parried=102 early=6 late=6 edge=6 absent=6 field=48 extra=0 choices=6")


if __name__=="__main__":
    verify(Path(sys.argv[1] if len(sys.argv)>1 else "captures/mvp/M08/bedienung/abnahme"))
