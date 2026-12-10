import bpy, glob, os, json
root=os.path.join(os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..")), "Assets", "Resources", "Models")
out={}
for f in sorted(glob.glob(root+"/*/*.fbx")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f)
    import mathutils
    mn=[1e9]*3; mx=[-1e9]*3; mats=[]
    for o in bpy.context.scene.objects:
        if o.type!='MESH': continue
        for m in o.material_slots:
            mats.append(m.material.name if m.material else None)
        for v in o.data.vertices:
            w=o.matrix_world@v.co
            for i in range(3):
                mn[i]=min(mn[i],w[i]); mx[i]=max(mx[i],w[i])
    key=os.path.relpath(f,root)[:-4]
    # blender coords -> unity: ux=-bx, uy=bz, uz=-by
    out[key]={"ux":[round(-mx[0],2),round(-mn[0],2)],"uy":[round(mn[2],2),round(mx[2],2)],"uz":[round(-mx[1],2),round(-mn[1],2)],"mats":mats}
json.dump(out,open(os.path.join(os.path.dirname(__file__), "..", "model_dims.json"),"w"),indent=0)
print("ok",len(out))
