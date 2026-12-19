"""Remove coplanar coverage in H1's static render mesh before FBX export.
Keep the original material batches and UVs: Unity links renderers and colliders by mesh name.
"""
from collections import defaultdict

EPS = .00004
TILE = 'M_F6_40cmTilePhoto'
CEILING = 'M_F6_CeilingPanels'
PLASTER = 'M_F6_PaleBlueGreyPlaster'


def join_landing_trim(vertices):
    # The four 70 mm strips originally met at their centre lines. Butt the ends flush.
    for axis in (0,1):
        lo = min(v.co[axis] for v in vertices)
        hi = max(v.co[axis] for v in vertices)
        for v in vertices:
            if abs(v.co[axis] - lo - .035) < EPS:
                v.co[axis] = lo + axis*.07
            elif abs(v.co[axis] - hi + .035) < EPS:
                v.co[axis] = hi - axis*.07


def rectangle(points):
    if len(points) != 4:
        return
    for axis in range(3):
        plane = points[0][axis]
        if any(abs(p[axis]-plane) > EPS for p in points):
            continue
        i, j = (axis+1)%3, (axis+2)%3
        x, y = points[0][i], points[0][j]
        u, v = points[2][i], points[2][j]
        if min(abs(x-u), abs(y-v)) < EPS:
            return
        a, b = points[1], points[3]
        if max(abs(a[i]-u),abs(a[j]-y),abs(b[i]-x),abs(b[j]-v)) < EPS:
            winding = (u-x)*(v-y)
        elif max(abs(a[i]-x),abs(a[j]-v),abs(b[i]-u),abs(b[j]-y)) < EPS:
            winding = -(u-x)*(v-y)
        else:
            return
        return (axis, round(plane,4), winding>0), (min(x,u),max(x,u),min(y,v),max(y,v))


def subtract(rect, cover):
    x,X,y,Y = rect
    a,b,c,d = cover
    a,b,c,d = max(a,x),min(b,X),max(c,y),min(d,Y)
    if b-a <= EPS or d-c <= EPS:
        yield rect
        return
    if a-x > EPS: yield (x,a,y,Y)
    if X-b > EPS: yield (b,X,y,Y)
    if c-y > EPS: yield (a,b,y,c)
    if Y-d > EPS: yield (a,b,d,Y)


def slice_quad(points, tex, axis, original, piece):
    # Preserve winding and interpolate along the original texture axes, including mirrored UVs.
    i,j = (axis+1)%3,(axis+2)%3
    corners = {}
    result = []
    for p,uv in zip(points,tex):
        right = abs(p[i]-original[1]) < EPS
        top = abs(p[j]-original[3]) < EPS
        corners[right,top] = uv
        q = list(p)
        q[i],q[j] = piece[right],piece[2+top]
        result.append(tuple(q))
    uvs = []
    for p in result:
        tx = (p[i]-original[0])/(original[1]-original[0])
        ty = (p[j]-original[2])/(original[3]-original[2])
        uvs.append(tuple(sum(corners[r,t][k]*wx*wy for r,wx in enumerate((1-tx,tx))
                             for t,wy in enumerate((1-ty,ty))) for k in (0,1)))
    return result,uvs


def stair_finish(key, plane, rect):
    # Only the vertical reveals of the U-shaped stair opening should show plaster.
    group, mat = key
    if mat not in (TILE,CEILING,'MAT_H1_Sanh_White'):
        return key
    axis,d,positive = plane
    x,X,y,Y = rect
    if ((axis == 1 and d == -17.78 and not positive and abs((Y-y)-7.2)<.001) or
        (axis == 0 and ((d == -7.25 and positive) or (d == -.05 and not positive))
         and abs(X-x-16)<.001)):
        return group.replace('_Stairs','_Building'),PLASTER
    return key


def clean_surfaces(batches):
    planes = defaultdict(list)
    changes = {}
    finishes = {}
    for key,(verts,faces,uvs) in batches.items():
        group,mat = key
        if group.startswith('Leaf_') or 'glass' in mat.lower() or 'clear' in mat.lower():
            continue
        for n,face in enumerate(faces):
            item = rectangle([verts[k] for k in face])
            if not item: continue
            plane,rect = item
            ident = (key,n)
            finish = stair_finish(key,plane,rect)
            if key != finish:
                finishes[ident] = finish
            x,X,y,Y = rect
            # Match both ends of the slab edge on the much wider wall. A T-junction
            # here can still leave a one-pixel crack when the camera turns.
            if plane == (1,-17.78,False) and mat == PLASTER and y < -7.25 and Y > -.05:
                changes[ident] = (1,rect,[(x,X,y,-7.25),(x,X,-7.25,-.05),(x,X,-.05,Y)])
            # Preserve trim over its backing. Prefer large uninterrupted faces of the same material.
            rank = (key != finish, mat == CEILING, mat == PLASTER, mat,
                    -round((X-x)*(Y-y),6), key, rect, n)
            planes[plane].append((x,X,y,Y,rank,ident))
    contacts = 0
    for plane, entries in planes.items():
        active = []
        for entry in sorted(entries):
            x,X,y,Y = entry[:4]
            active = [r for r in active if r[1]-x > EPS]
            for other in active:
                if min(Y,other[3])-max(y,other[2]) <= EPS: continue
                keep, cut = (entry,other) if entry[4] < other[4] else (other,entry)
                _,_,pieces = changes.setdefault(cut[5], (plane[0],cut[:4],[cut[:4]]))
                pieces[:] = [p for part in pieces for p in subtract(part,keep[:4])]
                contacts += 1
            active.append(entry)
    result = {key:([],[],[]) for key in batches}
    for key,(verts,faces,uvs) in batches.items():
        for n,face in enumerate(faces):
            ident = key,n
            dst = finishes.get(ident,key)
            out,polys,tex = result.setdefault(dst,([],[],[]))
            points = [verts[k] for k in face]
            uv = [uvs[k] for k in face]
            if ident in changes:
                axis,rect,pieces = changes[ident]
                fragments = (slice_quad(points,uv,axis,rect,p) for p in pieces)
            else:
                fragments = [(points,uv)]
            for coords,mapping in fragments:
                if dst[1] == PLASTER and all(abs(p[1]+17.78)<EPS for p in coords):
                    coords = [tuple(round(c,5) for c in p) for p in coords]
                polys.append(tuple(range(len(out),len(out)+len(coords))))
                out.extend(coords)
                tex.extend(mapping)
    report = dict(coplanarPairs=contacts,trimmedFaces=len(changes),stairReveals=len(finishes))
    return result, report
