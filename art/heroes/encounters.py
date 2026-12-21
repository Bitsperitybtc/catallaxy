"""Plant, recover, gesture. The authored contacts are at 60 ticks per second."""
from footwork import curve


def recover(stance, weight):
    # The forward foot takes the body's weight before the torso rises.
    # Preserve the grip for two-handed weapons. The crossed hand uncoils last.
    def react(turn, lean, depth, tip, reach, lift):
        p=list(stance)
        p[0]+=turn
        p[1]+=lean
        p[2]+=depth
        p[4]+=tip
        p[6]+=reach
        if len(p)==9:
            p[6]-=reach
            p[7]+=reach
            p[8]+=lift
        else:
            p[7]+=lift
            p[9]-=.59*reach
            p[10]-=.74*lift
        return tuple(p)
    catch=react(-.41,-.285,.128,-.271,.214,.143)
    yield_pose=react(.264,-.173,.073,.254,.146,.114)
    actions={
        'Flinch':curve((0,stance),(2,catch),(4,catch),(8,yield_pose),(13,stance)),
        'Break':curve((0,stance),(3,yield_pose),(6,catch),(9,react(-.17,.23,.208,-.248,-.07,-.09)),(17,stance))
    }
    for side,sign in [('R',-1),('L',1)]:
        rest=react(.16*sign,-.116,.02,.065,-.056,.061)
        load=react(-.27*sign,.20*weight,.134*weight,-.235,.163,-.113)
        actions['Brake'+side]=curve((0,load),(3,load),(8,rest),(14,stance))
    return actions


def runes(ready, raise_arm, gather, release, sigil, sweep, lift, plant, point):
    # The staff is a lever for compression. On the return stroke the
    # wrist crosses the body and the free hand calls the thread back.
    cup=(-.271,.216,.12,-.272,.918,-.392,-.71,.56,.201,-.628,.476,.538)
    pull=(.643,-.133,.096,.771,.69,.31,-.456,.482,.733,.001,.802,.775)
    apart=(0,-.071,.035,-1.47,.74,-.953,-.087,.67,.933,-.059,.722,.69)
    carve=(.219,.413,.303,.145,-.143,-.283,-.811,.137,.512,-.333,.215,-.851)
    return {
        'Work0':curve((0,ready),(9,carve),(17,sweep),(24,gather),(29,cup),(39,lift),
                      (43,apart),(50,point),(55,sigil),(60,ready)),
        'Work1':curve((0,ready),(8,raise_arm),(16,carve),(29,plant),(37,cup),(48,sigil),(60,ready)),
        'Work2':curve((0,ready),(9,cup),(18,raise_arm),(31,point),(39,pull),(48,release),(60,ready)),
        'Rewind':curve((0,ready),(6,release),(10,pull),(14,sweep),(20,ready))}


def wind(g):
    low=(-1.028,.324,.315,.166,.527,-.17,-.364,.504,.17,-.913,.487,.694)
    snap=(-.864,.203,.232,.208,.72,-.421,.196,.419,.029,-.946,.443,.712)
    arm=(.681,.125,.116,-.17,1.421,-.481,-.684,.96,.723,.177,.32,1.033)
    glide=(.453,.627,.526,-.486,.37,-.773,.027,.175,.391,-.683,.607,.392)
    b=g.bow
    return {
        'Reverse':curve((0,b),(2,g.fetch),(4,g.nock),(8,low),(9,snap),(14,g.down),(25,b)),
        'Art0':curve((0,g.nock),(3,g.loft),(6,arm),(9,b)),
        'Art1':curve((0,g.nock),(4,g.pull),(5,g.out),(8,g.fire),(16,b)),
        'Art2':curve((0,b),(2,arm),(5,g.down),(8,g.leap),(12,b)),
        'Art3':curve((0,b),(4,g.fetch),(7,g.nock),(11,low),(12,snap),(17,g.fire),(24,b)),
        'Art4':curve((0,b),(3,g.down),(6,glide),(10,glide),(12,g.leap),(14,b)),
        'Art5':curve((0,b),(3,g.down),(8,g.pull),(9,g.out),(12,g.leap),(19,b)),
        'Work0':curve((0,b),(11,g.fetch),(21,arm),(28,g.loft),(35,arm),(48,g.nock),(60,b)),
        'Work1':curve((0,b),(12,g.down),(21,glide),(33,g.down),(43,arm),(52,g.fetch),(60,b)),
        'Work2':curve((0,b),(8,g.fetch),(19,g.loft),(29,g.pull),(39,g.out),(49,g.fire),(60,b))}


def bells(g):
    hush=(-.214,.129,.072,-.816,1.224,-.241,-.522,.76,.304,-.421,.709,1.227)
    answer=(-.572,.201,.13,-.843,.622,-.761,.143,.518,.183,-.847,.713,.043)
    ward=(.327,.17,.184,.078,.297,-.013,-.814,.427,.581,-.498,.823,1.56)
    c=g.conduct
    return {
        'Pose':curve((0,c),(12,g.quiet),(33,g.high),(49,g.wide),(74,g.wide),(95,c)),
        'Work0':curve((0,c),(12,g.kneel),(26,hush),(32,g.quiet),(41,g.high),(52,g.wide),(60,c)),
        'Work1':curve((0,c),(10,hush),(19,answer),(28,g.beat),(39,g.high),(49,g.swing),(60,c)),
        'Work2':curve((0,c),(11,g.wide),(21,g.high),(27,g.swing),(38,ward),(47,g.beat),(60,c))}
