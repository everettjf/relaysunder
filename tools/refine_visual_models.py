# refine_visual_models.py — 为既有 Blender 模型添加次级结构。
# 学习与使用：先读 refine_models；由离线渲染流程调用，需保留方向帧和武器锚点契约。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Authored secondary structures for the colorful RTS asset library.

All components bake into existing layers. Nothing changes the runtime pivots,
weapon sockets, heading counts or draw-call budget.
"""
import math


def refine_models(ctx):
    unit=ctx['args'].unit;faction=ctx['args'].faction
    if unit in ['Tank','Hornet']:
        return  # Their second-pass geometry lives alongside the original model.
    box,cylinder,ring=[ctx[n] for n in ['box','cylinder','ring']]
    armor,dark,edge,panel,steel,glass,light=[ctx[n] for n in ['armor','dark','edge','panel','steel','recess','light']]

    def vent(name,x,y,z,w=.5,h=.3):
        box(name+' inset',(x,y,z),(w,h,.045),dark,.014)
        for i in range(6):
            box(name+' louver',(x-w*.41+i*w*.164,y,z+.028),(w*.065,h*.88,.025),steel,.004)

    def hatch(name,x,y,z,w=.5,h=.35):
        box(name+' gasket',(x,y,z),(w+.06,h+.06,.035),dark,.018)
        box(name+' plate',(x,y,z+.033),(w,h,.045),panel,.024)
        box(name+' handle',(x,y,z+.071),(w*.35,.045,.04),steel,.008)

    def plates(name,x,y,z,count,step,w,h,axis='X'):
        for i in range(count):
            xx=x+i*step if axis=='X' else x
            yy=y+i*step if axis=='Y' else y
            box(name+' seam',(xx,yy,z),(w+.035,h+.035,.055),dark,.012)
            box(name+' armor',(xx,yy,z+.035),(w,h,.055),armor,.018)

    def ring_segments(name,x,y,z,radius,count=12):
        for i in range(count):
            a=i*math.tau/count
            piece=box(name,(x+radius*math.cos(a),y+radius*math.sin(a),z),(.23,.15,.10),panel,.02)
            piece.rotation_euler[2]=a
            if i%3==0:
                cap=box(name+' indicator',(x+radius*math.cos(a),y+radius*math.sin(a),z+.065),(.075,.045,.025),edge,.005)
                cap.rotation_euler[2]=a

    if unit in ['Artillery','Medic','Harvester','Atlas']:
        ctx['layer']='hull' if unit=='Artillery' else 'body'
        deck={'Artillery':.88,'Medic':.72,'Harvester':.73,'Atlas':.82}[unit]
        shoulder_z={'Artillery':(.79,.74),'Medic':(.64,.68),'Harvester':(.78,.80),'Atlas':(.81,.68)}[unit][faction=='Veil']
        for side in [-1,1]:
            # Equipment is kept on the shoulders, clear of turret bearing/cargo/workshop tool.
            y=side*(1.06 if unit=='Artillery' else .88)
            if faction!='Resonance':plates('Layered shoulder',-1.05,y,shoulder_z,3,.62,.49,.27)
            box('Front lamp housing',(1.37,side*.60,deck),(.22,.20,.13),dark,.025)
            box('Driving lamp',(1.49,side*.60,deck),(.024,.13,.065),light,.005)
            cylinder('Rear exhaust',(-1.42,side*.64,deck),.095,.35,steel,'X')
            cylinder('Exhaust throat',(-1.60,side*.64,deck),.066,.015,dark,'X')
        if unit=='Artillery':
            vent('Engine cooling',-1.42,0,1.22 if faction=='Bastion' else 1.15 if faction=='Veil' else .81,.52,.50)
            ctx['layer']='turret'
            z=1.56 if faction=='Bastion' else 1.30 if faction=='Veil' else 1.82
            hatch('Breech access',-.55,0,z,.48,.43)
            for side in [-1,1]:
                box('Breech cheek',(-.15,side*.54,z-.18),(.63,.12,.24),panel,.025)
                cylinder('Recoil pivot',(.35,side*.51,z-.25),.12,.09,steel,'Y')
            if faction=='Resonance':ring_segments('Induction crown',-.25,0,1.80,.53,8)
        elif unit=='Medic':
            hatch('Cab access',.73,0,1.31,.42,.34)
            for side in [-1,1]:
                box('Tool case',(-.63,side*.66,1.02),(.60,.16,.30),panel,.025)
                box('Service chevron',(-.63,side*.75,1.04),(.36,.022,.07),edge,.008)
            if faction=='Resonance':ring_segments('Service array',-.55,0,1.39,.51,8)
        elif unit=='Harvester':
            vent('Cab intake',.73,0,1.67,.54,.41)
            for side in [-1,1]:
                box('Hopper inset',(-.70,side*.745,1.08),(1.18,.035,.29),panel,.02)
                for x in [-1.20,-.72,-.24]:
                    box('Hopper external brace',(x,side*.79,1.09),(.085,.09,.46),steel,.012)
            # Interior remains empty; real cargo is a runtime overlay.
        else:
            for side in [-1,1]:
                box('Launch service locker',(-.62,side*.61,.96),(1.3,.25,.25),panel,.025)
                for x in [-1.04,-.53,-.02]:box('Locker door seam',(x,side*.755,.97),(.025,.02,.19),steel,.003)
            hatch('Cab roof',1.52,0,1.46 if faction=='Bastion' else 1.24,.40,.40)
            for x in [-1.4,.2]:
                cylinder('Missile clamp',(x,0,1.78 if faction=='Bastion' else 1.45 if faction=='Veil' else 1.3),
                         .335 if faction=='Bastion' else .28,.09,steel,'X')

    elif unit in ['Skyhammer','Kestrel','Marauder','Lifter','Wisp']:
        ctx['layer']='body'
        if unit=='Wisp':
            cylinder('Sensor gimbal',(.23,0,.25),.18,.14,dark)
            box('Sensor optical aperture',(.36,0,.24),(.08,.15,.09),glass,.014)
            box('Nose marking',(.04,0,.39),(.24,.075,.025),edge,.007)
            return
        if faction=='Resonance':
            radius={'Skyhammer':1.0,'Kestrel':.92,'Marauder':1.02,'Lifter':1.3}[unit]
            center={'Skyhammer':-.4,'Kestrel':-.6,'Marauder':-.35,'Lifter':-.25}[unit]
            ring_segments('Segmented lift armor',center,0,.29,radius)
            vent('Dorsal electronics',-.92,0,.34,.40,.28)
        elif unit in ['Skyhammer','Kestrel']:
            for side in [-1,1]:
                hatch('Wing equipment',-.83,side*.93,.17,.47,.27)
                box('Wing identification panel',(-1.12,side*1.23,.17),(.24,.14,.045),edge,.01)
                vent('Engine intake',-1.12,side*.46,.38,.52,.20)
                cylinder('Nozzle collar',(-1.87,side*.40,.10),.17,.12,steel,'X')
                cylinder('Nozzle cavity',(-1.936,side*.40,.10),.12,.02,dark,'X')
            box('Canopy spine',(.86,0,.55),(.45,.035,.035),steel,.008)
        elif unit=='Marauder':
            ring_segments('Duct armored sectors',-.3 if faction=='Bastion' else -.5,0,
                          1.02 if faction=='Bastion' else .48,1.36 if faction=='Bastion' else 1.05)
            for side in [-1,1]:
                box('Gunship cheek',(.14,side*.43,.35),(.63,.13,.20),panel,.024)
                vent('Turbine intake',-1.12,side*.25,.46,.43,.22)
        else:
            for side in [-1,1]:
                box('Transport side door',(-.18,side*.44,.21),(.80,.045,.36),panel,.035)
                box('Door window',(.02,side*.47,.33),(.34,.025,.12),glass,.013)
                box('Rescue identification panel',(-.42,side*.475,.21),(.12,.025,.20),edge,.009)
            vent('Transport cooling',-.79,0,.80 if faction=='Bastion' else .42,.48,.48)

    elif unit=='Corsair':
        # Gunboat: a short rail either side of the wheelhouse, side glass and a stern hatch, at the frigate's detail scale.
        ctx['layer']='body'
        deck=.56 if faction=='Bastion' else .48 if faction=='Veil' else .52
        for side in [-1,1]:
            for x in [-1.25,-.7,-.15,.4]:
                cylinder('Deck stanchion',(x,side*.40,deck+.14),.016,.22,steel,vertices=8)
            box('Deck safety rail',(-.42,side*.40,deck+.25),(1.75,.024,.024),steel,.005)
            box('Wheelhouse side glass',(-.3,side*(.37 if faction=='Bastion' else .27),.94 if faction=='Bastion' else .76),(.42,.03,.13),glass,.012)
        hatch('Stern hatch',-1.3,0,deck+.2,.34,.4)
        if faction=='Resonance':ring_segments('Drive ring sectors',-.95,0,.66,.72)

    elif unit=='Tidebreaker':
        ctx['layer']='body'
        deck=.75 if faction=='Bastion' else .60 if faction=='Veil' else .66
        for side in [-1,1]:
            for x in [-1.65,-1.0,-.35,.30,.95]:
                cylinder('Deck stanchion',(x,side*.50,deck+.18),.018,.28,steel,vertices=8)
            box('Deck safety rail',(-.35,side*.50,deck+.32),(2.8,.028,.028),steel,.005)
            for x in [-1.4,-.75]:
                cylinder('Exhaust stack',(x,side*.27,deck+.18),.10,.37,dark)
                cylinder('Stack lip',(x,side*.27,deck+.375),.12,.04,steel)
            box('Bridge side glass',(.28,side*.41,1.24 if faction=='Bastion' else 1.02),(.51,.035,.16),glass,.015)
        hatch('Stern hatch',-2.05,0,deck+.28,.45,.51)
        if faction=='Resonance':ring_segments('Naval ring sectors',-.9,0,.87,1.08)

    elif unit in ['Aegis','Sentinel','PhotonArray','ChronoChamber','FieldEmitter']:
        ctx['layer']='body'
        for side in [-1,1]:
            for x in [-.65,.50]:
                box('Layered foundation foot',(x,side*.69,.18),(.43,.35,.16),steel,.022)
                box('Base flank plate',(x,side*.65,.42),(.42,.10,.25),panel,.024)
                cylinder('Foundation fastener',(x,side*.75,.28),.043,.035,edge,vertices=12)
            box('Lower service conduit',(-.32,side*.56,.54),(1.05,.065,.075),steel,.012)
        if unit=='Aegis':
            for side in [-1,1]:
                box('Launcher side inset',(-.20,side*.69,1.0),(.82,.07,.26),panel,.02)
                for x in [-.49,-.28,-.07,.14]:
                    box('Side cooling rib',(x,side*.735,1.0),(.052,.045,.19),steel,.006)
            if faction!='Resonance':
                box('Tracker glass',(1.157 if faction=='Bastion' else .86,0,1.10 if faction=='Bastion' else .90),(.018,.32,.16),glass,.007)
            if faction=='Resonance':ring_segments('Interceptor crown',0,0,1.02,.68,8)
        elif unit=='Sentinel':
            for side in [-1,1]:
                box('Ammo feed cassette',(-.18,side*.46,.88),(.50,.21,.40),panel,.024)
                cylinder('Carriage pivot',(-.10,side*.59,.90),.12,.08,steel,'Y')
            cylinder('Bearing lip',(-.1,0,.68),.47,.065,steel)
            box('Tracking sensor',(.34,0,1.07),(.23,.29,.20),dark,.02)
            box('Tracking optics',(.46,0,1.07),(.022,.19,.10),light,.006)
        elif unit=='PhotonArray':
            for side in [-1,1]:
                vent('Emitter heat sink',-.15,side*.42,1.33 if faction=='Bastion' else 1.46,.62,.24)
                box('Capacitor jacket',(-.93,side*.32,.89),(.33,.27,.36),panel,.025)
                cylinder('Coolant pipe',(-.58,side*.63,.95),.043,.8,steel,'X',12)
            if faction=='Resonance':ring_segments('Photon shield sectors',-.25,0,1.08,.72,8)
        elif unit=='ChronoChamber':
            for side in [-1,1]:
                box('Pylon inner armor',(.23,side*.66,1.39),(.11,.29,.98),panel,.015)
                for z in [.99,1.31,1.63,1.95]:
                    box('Pylon conductor',(.30,side*.66,z),(.045,.19,.07),steel,.009)
            ring_segments('Chrono coils',0,0,1.49,.9,12)
            vent('Chamber heat exchanger',-.84,0,.73,.41,.52)
        else:
            ring_segments('Shield crown plates',0,0,1.16,.62,8)
            for side in [-1,1]:
                for z in [.64,.81,.98]:
                    cylinder('Capacitor collar',(-.85,side*.38,z),.21,.035,steel)
            hatch('Field control access',.77,0,.67,.35,.39)

    elif unit=='Shipyard':
        ctx['layer']='body'
        for side in [-1,1]:
            for x in [.65,1.15,1.65]:
                hatch('Pier service cover',x,side*1.50,.59,.29,.53)
                cylinder('Mooring bollard',(x,side*1.89,.57),.07,.24,steel)
                cylinder('Bollard cap',(x,side*1.89,.70),.10,.045,dark)
            # Railings follow the outer pier, leaving the launch channel open.
            box('Pier rail',(1.17,side*1.95,.88),(1.16,.035,.045),steel,.006)
            for z in ([.68,.95,1.22,1.49,1.76,2.03] if faction!='Resonance' else [.68,.95,1.22,1.49]):
                box('Gantry ladder rung',(.25,side*1.52,z),(.08,.30,.035),steel,.006)
            box('Gantry lower brace',(.06,side*1.5,.51),(.63,.60,.22),panel,.03)
        if faction!='Resonance':
            for y in [-1.2,-.6,0,.6,1.2]:
                box('Crane truss joint',(.29,y,2.43),(.045,.17,.28),steel,.012)
            cylinder('Hoist cable',(.35,0,1.85),.018,.67,steel,vertices=8)
            cylinder('Hook block',(.35,0,1.50),.12,.16,dark)
            vent('Control house cooling',-.72,0,1.29 if faction=='Bastion' else 1.40,.43,.51)
        else: ring_segments('Dock induction segments',0,0,.45,1.20)
