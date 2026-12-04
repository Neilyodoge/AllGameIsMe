"""Decode Unity streamed/dense/constant animation scalars without resampling."""
import struct

def flat(rows):
    return [x for row in rows for x in row]

def unpack_curves(tree, paths):
    muscle = tree['m_MuscleClip']; end = muscle['m_StopTime']
    packed = muscle['m_Clip']['data']; stream = packed['m_StreamedClip']
    raw = struct.pack('<%dI' % len(stream['data']), *stream['data'])
    channels = [[] for _ in range(stream['curveCount'])]; pos = 0
    while pos < len(raw):
        time, count = struct.unpack_from('<fI', raw, pos); pos += 8
        for _ in range(count):
            index, a, b, c, d = struct.unpack_from('<I4f', raw, pos); pos += 20
            channels[index].append((time, a, b, c, d))
    scalar = []; polynomial_error = 0.0
    for channel in channels:
        keys = []; previous = None
        for t, a, b, c, d in channel:
            if t > 1e20: break
            if t < -1e20:
                previous = (t,a,b,c,d); continue
            slope_in = c
            if previous and previous[0] >= 0:
                pt,pa,pb,pc,pd = previous; dt = t-pt
                expected = ((pa*dt+pb)*dt+pc)*dt+pd
                # Zero coefficients are Unity's stepped/constant segment encoding.
                if pa == pb == pc == 0:
                    slope_in = 0
                    if abs(pd-d) > 1e-6 and keys: keys[-1][3] = 1e30
                else:
                    polynomial_error = max(polynomial_error, abs(expected-d))
                    slope_in = (3*pa*dt+2*pb)*dt+pc
            keys.append([t,d,slope_in,c]); previous=(t,a,b,c,d)
        if not keys:
            if not previous: raise ValueError('Empty streamed channel')
            keys=[[0,previous[4],0,0],[max(end,0.001),previous[4],0,0]]
        scalar.append(keys)
    dense=packed['m_DenseClip']; n=dense['m_CurveCount']
    for i in range(n):
        keys=[]
        for f in range(dense['m_FrameCount']):
            t=dense['m_BeginTime']+f/dense['m_SampleRate']
            value=dense['m_SampleArray'][f*n+i]
            before=dense['m_SampleArray'][max(0,f-1)*n+i]
            after=dense['m_SampleArray'][min(dense['m_FrameCount']-1,f+1)*n+i]
            keys.append([t,value,(value-before)*dense['m_SampleRate'],(after-value)*dense['m_SampleRate']])
        scalar.append(keys)
    for value in packed['m_ConstantClip']['data']:
        scalar.append([[0,value,0,0],[max(end,0.001),value,0,0]])
    result=[]; cursor=0
    for binding in tree['m_ClipBindingConstant']['genericBindings']:
        # Duckov stores seven Animator root-motion scalar channels. Its movement
        # controller drives locomotion, so consume these without binding transforms.
        if binding['typeID']==95 and binding['customType']==8 and 7<=binding['attribute']<=13:
            cursor+=1
            continue
        attr=binding['attribute']; width=4 if attr==2 else 3
        if binding['typeID']!=4 or attr not in [1,2,3,4]:
            raise ValueError(f'Unsupported binding {binding}')
        path=paths.get(binding['path'])
        if path is None: raise ValueError(f'Unresolved bone hash {binding}')
        prop={1:'m_LocalPosition',2:'m_LocalRotation',3:'m_LocalScale',4:'localEulerAnglesRaw'}[attr]
        for axis in 'xyzw'[:width]:
            result.append({'path':path,'property':prop+'.'+axis,'keys':flat(scalar[cursor])})
            cursor+=1
    if cursor!=len(scalar): raise ValueError(f'Channel coverage {cursor}/{len(scalar)}')
    if polynomial_error>0.015: raise ValueError(f'Invalid cubic decode: {polynomial_error}')
    return result, polynomial_error

