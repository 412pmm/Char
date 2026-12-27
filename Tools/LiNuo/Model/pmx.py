"""Read geometry, bones and vertex morphs of PMX 2.0."""
import struct
import sys

class Pmx:
    def __init__(self, path):
        with open(path, 'rb') as file:
            read = file.read
            def get(fmt):
                fmt = '<'+fmt
                return struct.unpack(fmt, read(struct.calcsize(fmt)))
            def item(fmt='i'):
                return get(fmt)[0]
            def string():
                return read(item()).decode(codec)
            assert read(4)==b'PMX ' and item('f')==2
            utf, extra, vs, ts, ms, bs, mos, rs = read(item('B'))
            codec = ('utf-16le','utf-8')[utf]
            vi = {1:'B',2:'H',4:'I'}[vs]
            ti, bi = ({1:'b',2:'h',4:'i'}[n] for n in (ts,bs))
            self.name, _, self.comment, _ = (string() for i in range(4))
            self.vertices = []
            for i in range(item()):
                pos, normal, uv = get('3f'), get('3f'), get('2f')
                read(extra*16)
                mode = item('B')
                bones = get(bi*[1,2,4,2][mode])
                if mode == 0:
                    weights = [1]
                elif mode == 2:
                    weights = get('4f')
                else:
                    w = item('f')
                    weights = [w,1-w]
                    if mode==3:
                        read(36)  # SDEF approximated with linear skinning
                edge = item('f')
                self.vertices.append((pos,normal,uv,[(b,w) for b,w in zip(bones,weights) if b>=0 and w>0],edge))
            self.indices = get(str(item())+vi)
            textures = [string() for i in range(item())]
            self.slots = []
            start = 0
            for i in range(item()):
                name, en = string(), string()
                color = get('4f')
                read(28)
                flags = item('B')
                read(20)
                tex = item(ti)
                read(ts+1)
                read(ts if item('B')==0 else 1)
                memo, count = string(), item()
                self.slots.append((name,en,textures[tex] if tex>=0 else '',color,flags,start,count))
                start += count
            assert start == len(self.indices)
            self.bones = []
            for i in range(item()):
                name, en, pos = string(), string(), get('3f')
                parent, layer, flags = get(bi+'iH')
                read(bs if flags&1 else 12)
                if flags&0x300: read(bs+4)
                if flags&0x400: read(12)
                if flags&0x800: read(24)
                if flags&0x2000: read(4)
                if flags&0x20:
                    read(bs+8)
                    for _ in range(item()):
                        read(bs)
                        if item('B'): read(24)
                self.bones.append((name,en,pos,parent))
            self.morphs = []
            for i in range(item()):
                name, en, panel, mode, size = string(), string(), *get('BBi')
                if mode==1:
                    self.morphs.append((name,[(item(vi),get('3f')) for j in range(size)]))
                else:
                    read(size*[mos+4,vs+12,bs+28,*([vs+16]*5),ms+113][mode])
                    print('Skipped non-vertex morph:',name,mode)

if __name__=='__main__':
    model = Pmx(sys.argv[1])
    print(model.name,len(model.vertices),len(model.indices)//3,len(model.bones),len(model.morphs))
    print('bounds',[(min(c),max(c)) for c in zip(*(v[0] for v in model.vertices))])
    for i, slot in enumerate(model.slots):
        print(i,*slot)
    for i,(name,en,pos,parent) in enumerate(model.bones):
        if i<38 or name in ('頭','左目','右目'):
            print(i,name,en,[round(c*.08,5) for c in pos],parent)
    print('morphs:',[name for name,_ in model.morphs])

