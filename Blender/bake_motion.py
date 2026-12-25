"""Run in Blender 5.3 with Fernlicht.blend open. Curves are editable in Action Editor."""
import bpy,math,json
from pathlib import Path
base=Path(__file__).resolve().parents[1]
rig=bpy.data.objects['Fernlicht_RunRig']
channels=[]
def action(name,obj):
    act=bpy.data.actions.get(name) or bpy.data.actions.new(name)
    act.use_fake_user=True
    data=obj.animation_data_create()
    data.action=act
    if not hasattr(act,'slots'): # Blender 4.3 (untested)
        bag=act
    else: # Blender 5.x: fcurves live in the channelbag of an action slot
        from bpy_extras import anim_utils
        slot=next((q for q in act.slots if q.target_id_type in ('OBJECT','UNSPECIFIED')),None) or act.slots.new('OBJECT',obj.name)
        data.action_slot=slot
        bag=anim_utils.action_ensure_channelbag_for_slot(act,slot)
    for f in list(bag.fcurves):bag.fcurves.remove(f)
    return bag
def curve(act,path,i,keys,offset=0,scale=1,loop=True):
    f=act.fcurves.new(path,index=i)
    n=len(keys)
    for k in (range(-n,2*n+1) if loop else range(n)):
        p=f.keyframe_points.insert(1+k*24/(n if loop else n-1),offset+scale*keys[k%n])
        p.interpolation='BEZIER'
        p.handle_left_type=p.handle_right_type='AUTO_CLAMPED'
    f.update()
    channels.append([round((f.evaluate(1+24*j/(120 if loop else 119))-offset)/scale,6) for j in range(120)])
def opposite(a):return a[4:]+a[:4]
for walk in [False,True]:
    act=action('Aurora.Walk' if walk else 'Aurora.Run',rig)
    def joint(b,i,keys,off=0):
        curve(act,'pose.bones["'+b+'"].'+('location' if b=='root' else 'rotation_euler'),i,keys,off)
    joint('root',2,([.015,.009,-.011,0] if walk else [.049,.016,-.025,-.002])*2)
    joint('spine',0,([.033,.045,.055,.041] if walk else [.126,.158,.176,.141])*2)
    joint('spine',1,[0,.027,.039,.025,0,-.027,-.039,-.025])
    for name,run,slow,off in [
      ('thigh',[.07,.48,.64,.34,-.07,-.46,-.59,-.34],[.03,.22,.35,.23,-.03,-.21,-.35,-.24],0),
      ('shin',[.04,.09,.24,.71,1.08,.76,.19,.04],[.01,.04,.11,.25,.49,.31,.05,0],0),
      ('upper_arm',[.07,-.36,-.59,-.46,-.07,.36,.56,.45],[.04,-.14,-.27,-.23,-.04,.14,.27,.23],.172),
      ('forearm',[-.49,-.65,-.79,-.67,-.49,-.39,-.27,-.33],[-.08,-.14,-.2,-.18,-.09,-.03,.02,-.03],-.293)]:
        keys=slow if walk else run
        joint(name+'.L',0,keys,off);joint(name+'.R',0,opposite(keys),off)
    joint('head',0,([-.02,-.023,-.032,-.026] if walk else [-.06,-.075,-.092,-.072])*2)
    joint('head',1,[.003,-.009,-.017,-.014,-.003,.009,.017,.014])
rig.animation_data.action=bpy.data.actions['Aurora.Run']
# Local axis preview tracks. Export normalized channels for runtime joint retargeting.
for name,i,scale,keys in [
('wolf',2,.052,[.08,.83,.94,.55,-.08,-.83,-.94,-.55]),
('houndPaw',0,.67,[1,.45,.03,0,0,0,.03,.69]),
('squirrel',3,.19,[.13,.77,1,.74,.15,0,0,.01]),
('silverback',1,.08,[-.14,.42,.95,.8,.14,-.42,-.95,-.8]),
('fin',2,.61,[-.45,.28,.97,.86,.45,-.28,-.97,-.86]),
('wing',1,.9,[.13,.91,1,.56,-.13,-.91,-1,-.56]),
('birdWing',1,.76,[.28,.88,1,.82,.16,-.81,-1,-.4]),
('bugLeg',0,.49,[.11,.81,1,.35,0,0,0,0]),
('pincer',2,.17,[0,.31,.98,.79,.42,.03,-.1,-.12]),
('foxTail',2,.47,[-.56,.19,.89,1,.56,-.19,-.89,-1]),
('apeFace',0,.039,[-.83,-.19,.67,1,.71,.22,-.37,-.91]),
('beetle',3,.022,[0,.51,1,.41,0,.51,1,.41])]:
    obj=bpy.data.objects[name]
    curve(action('Aurora.'+name,obj),'location' if i==3 else 'rotation_euler',min(i,2),keys,({'squirrel':.49,'beetle':.49}.get(name,0) if i==3 else 0),scale)
for name,bone,keys,scale in [
('Collapse','spine',[0,.015,.082,.26,.56,.93,1,.954,.99,1],1.38),
('Strike','upper_arm.R',[0,-.04,-.13,.24,.94,1,.79,.48,.22,.07,0],-1.6),
('Lunge','spine',[0,.028,.11,.29,.71,.96,1],.41),
('Recoil','forearm.R',[0,.03,.14,.41,.76,1],-.32),
('Reach','upper_arm.R',[0,.11,.46,.88,1],-2.12),
('Jump','thigh.L',[0,.16,.53,.85,1,.96,.83,.57,.31],-.79),
('Land','shin.R',[0,.54,1,.96,.73,.45,.21,.05,0],.65),
('Sneak','spine',[0,.055,.21,.49,.79,.96,1],.54),
('Tether','upper_arm.R',[0,.59,.98,1,.99,.96,.87,.52,0],-2.12),
('Guard','upper_arm.L',[0,.04,.32,.78,.96,1],-1.11),
('Talk','head',[0,.22,.71,.36,-.23,-.33,.06,.18,0],.12),
('Windup','spine',[0,.18,.64,.98,.93,.6,.25,.07,0],-.39)]:
    curve(action('Aurora.'+name,rig),'pose.bones["'+bone+'"].rotation_euler',0,keys,0,scale,False)
rig.animation_data.action=bpy.data.actions['Aurora.Run']
# 50..62. Two alternating stance phases and two flight phases. The shin lags the hip.
act=action('Solstice.Sprint',rig)
joint('root',2,[.061,.012,-.039,-.007]*2)
joint('spine',0,[.234,.27,.25,.207]*2)
joint('spine',1,[.013,.051,.056,.031,-.013,-.051,-.056,-.031])
for part,keys,offset in [
 ('thigh',[.12,.66,.82,.39,-.18,-.78,-.91,-.56],0),
 ('shin',[.12,.09,.38,1.14,1.83,1.39,.54,.11],0),
 ('upper_arm',[.15,-.55,-.98,-.78,-.15,.62,.91,.72],.172),
 ('forearm',[-1.02,-1.23,-1.28,-1.14,-1.02,-.88,-.77,-.83],-.293)]:
    joint(part+'.L',0,keys,offset);joint(part+'.R',0,opposite(keys),offset)
joint('head',0,[-.17,-.193,-.17,-.14]*2)
joint('head',1,[-.007,-.021,-.025,-.014,.007,.021,.025,.014])
# 63..69. The planted hips stay at the same origin; impact is at 6.86 / 24.
act=action('Solstice.Cross',rig)
def track(bone,index,keys):
    curve(act,'pose.bones["'+bone+'"].rotation_euler',index,keys,0,1,False)
track('pelvis',2,[0,.037,.081,-.032,-.19,-.17,-.12,-.06,-.02,0,0,0,0,0,0])
track('spine',2,[0,.093,.132,-.068,-.31,-.27,-.11,.03,.067,.041,.013,0,0,0,0])
track('upper_arm.R',0,[0,-.17,-.41,-1.03,-1.62,-1.49,-1.14,-.83,-.69,-.61,-.51,-.34,-.14,-.04,0])
track('forearm.R',0,[0,-.79,-1.21,-.65,-.08,-.24,-.84,-1.24,-1.4,-1.21,-.91,-.63,-.43,-.17,0])
track('upper_arm.L',0,[0,-.39,-.62,-.51,-.3,-.25,-.36,-.49,-.54,-.48,-.41,-.32,-.21,-.08,0])
track('forearm.L',0,[0,-.57,-1.12,-1.49,-1.71,-1.66,-1.53,-1.44,-1.23,-1.07,-.88,-.69,-.44,-.15,0])
track('spine',0,[0,-.019,-.046,.029,.125,.11,.08,.04,.01,-.01,-.016,-.01,-.005,0,0])
# 70..72. Muzzle rise with a secondary settling motion.
act=action('Solstice.Pulse',rig)
track('spine',0,[0,-.074,-.105,-.051,.002,.016,.006,0,0])
track('upper_arm.R',0,[0,-.28,-.19,-.086,.034,.045,.009,0,0])
track('forearm.R',0,[0,-.22,-.27,-.084,.014,.049,.008,0,0])
# Species-specific anticipation, contact and recovery. Positive samples extend.
for name,keys in [
 ('foxHead',[0,-.08,-.23,-.27,.09,.96,.78,.31,.05,0]),
 ('squirrelHead',[0,-.23,-.38,-.24,.31,1,.56,.14,-.06,0]),
 ('beetleHead',[0,-.04,-.23,-.36,-.14,1,.91,.45,.12,0]),
 ('wolfHead',[0,-.13,-.27,-.28,.21,1,.81,.41,.19,0]),
 ('pincer',[0,-.16,-.33,-.43,-.22,1,.59,.19,.04,0]),
 ('silverback',[0,-.24,-.58,-.71,-.36,1,.87,.49,.16,0])]:
    obj=bpy.data.objects[name]
    old=obj.animation_data.action if obj.animation_data else None
    curve(action('Solstice.Attack.'+name,obj),'rotation_euler',0,keys,0,.52,False)
    obj.animation_data.action=old
rig.animation_data.action=bpy.data.actions['Solstice.Sprint']
rows=list(zip(*channels))
(base/'Unity/Assets/Resources/RunCycle.csv').write_text(''.join(','.join(map(str,row))+'\n' for row in rows))
p=base/'Fernlicht.html'
s=p.read_text();i=s.index('const RUN_CYCLE=');j=s.index('function RunPose',i)
p.write_text(s[:i]+'const RUN_CYCLE='+json.dumps(rows,separators=(',',':'))+';\n'+s[j:])
bpy.context.scene.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath,compress=True)
print('BAKED',len(channels))
