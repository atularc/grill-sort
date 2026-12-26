"""Bottom-bar buttons for a build without boosters (user 2026-12-26: "number 4", then "I asked for depth, not this weird
outline"): plain cream symbols on one dark brown round button, like the dark HUD pills at the top. The depth is only a
thick darker lower edge, soft light at the top and soft shadows: no rim, ring or outline. 312 px, shown at 156. The "off"
look is a dimmed symbol with its own slash / x, so no red slash goes over it. NEW files (the blue bar_*.png of
make_bar_tiles.py stay):
  Art/V2/UI/bar_round_<sound|music|vibrate|restart>.png, bar_round_<sound|music|vibrate>_off.png
Run from the repo root: python -I Tools/ArtPipeline/make_bar_round.py
"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
UI='Assets/GrillSort/Art/V2/UI/'; OUT,K=312,4; S=OUT*K; U=S/156          # U = one pixel of the 156 px button
def blur(m,px): return m.filter(ImageFilter.GaussianBlur(px*U))
def step(m,at,g=10): return m.point(lambda v:max(0,min(255,(v-at)*g)))
def glyph(n,off):
    m=Image.new('L',(S,S)); d=ImageDraw.Draw(m); P=lambda x,y:((78+x)*U,(78+y)*U); w=lambda v:round(v*U)
    def cap(x,y,r): d.ellipse([*P(x-r,y-r),*P(x+r,y+r)],fill=255)
    def arc(ox,oy,r,a,b,t):
        d.arc([*P(ox-r-t/2,oy-r-t/2),*P(ox+r+t/2,oy+r+t/2)],a,b,255,w(t))
        for q in(a,b): cap(ox+r*np.cos(np.radians(q)),oy+r*np.sin(np.radians(q)),t/2)
    def line(x1,y1,x2,y2,t): d.line([P(x1,y1),P(x2,y2)],255,w(t)); cap(x1,y1,t/2); cap(x2,y2,t/2)
    if n=='sound':
        d.rounded_rectangle([*P(-38,-12),*P(-16,12)],w(4),fill=255); d.polygon([P(-26,-11),P(-2,-31),P(-2,31),P(-26,11)],fill=255)
        if off: line(13,-10,33,10,8); line(33,-10,13,10,8)
        else: arc(-4,0,21,-40,40,7.5); arc(-4,0,38,-44,44,7.5)
    if n=='music':
        d.ellipse([*P(-34,9),*P(-7,33)],fill=255); d.ellipse([*P(9,3),*P(36,27)],fill=255)
        d.rectangle([*P(-15.5,-24),*P(-7,21)],fill=255); d.rectangle([*P(27.5,-30),*P(36,15)],fill=255); d.polygon([P(-15.5,-25),P(36,-34),P(36,-18),P(-15.5,-9)],fill=255)
    if n=='vibrate':
        d.rounded_rectangle([*P(-17,-33),*P(17,33)],w(8),fill=255); d.rounded_rectangle([*P(-10,-24),*P(10,16)],w(2),fill=0); d.ellipse([*P(-3.2,21),*P(3.2,27.4)],fill=0)
        if not off:
            for s in(-1,1): line(26*s,-13,26*s,13,6.5); line(37*s,-6,37*s,6,6.5)
    if n=='restart':
        arc(0,2,25.5,-20,262,9); y=2-25.5; d.polygon([P(-3,y-16),P(-3,y+16),P(20,y)],fill=255)
    m=step(blur(m,1.2),110)
    if off and n!='sound':                                                  # a gap, then the slash itself
        q=ImageDraw.Draw(m)
        for t,f in((17,0),(8,255)):
            q.line([P(-33,-33),P(33,33)],f,w(t))
            for a in(-33,33): q.ellipse([*P(a-t/2,a-t/2),*P(a+t/2,a+t/2)],fill=f)
    return m
A=lambda *c: np.array(c,float)
TOP,BOTTOM,SIDE,ON,OFF=A(122,66,31),A(98,50,21),A(60,27,9),A(255,243,214),A(168,122,86)
CX,CY,R,THICK=78,72.5,69,7
yy,xx=np.mgrid[0:S,0:S]
def inside(r,dy=0): return r*U-np.hypot(xx-CX*U,yy-(CY+dy)*U)               # distance to the edge, > 0 inside
def edge(d): return np.clip(d/(.7*U)+.5,0,1)
def mix(b,c,a): return b+(c-b)*a[...,None]
def button(n,off=False):
    sh=nd.gaussian_filter(np.clip(inside(R-1.5,THICK+2.5)/U+.5,0,1),2.2*U)*.42                                                 # shadow on the wood
    body=np.maximum(edge(inside(R)),edge(inside(R,THICK))); body=np.maximum(body,edge(np.minimum(R*U-np.abs(xx-CX*U),np.minimum(yy-CY*U,(CY+THICK)*U-yy))))
    al=1-(1-sh)*(1-body); rgb=mix(np.ones((S,S,3))*A(50,20,5),SIDE,body)
    face=edge(inside(R)); t=np.clip((yy-(CY-R)*U)/(2*R*U),0,1); t=(t*t*(3-2*t))[...,None]; rgb=rgb*(1-face[...,None])+(TOP*(1-t)+BOTTOM*t)*face[...,None]
    rgb=mix(rgb,A(196,122,68),np.exp(-((np.clip(inside(R)/U,0,99)-2.6)/2.6)**2)*np.clip((CY*U-yy)/(R*U),0,1)**1.3*face*.45)    # soft light along the top
    g=np.roll(np.asarray(glyph(n,off)).astype(float)/255,round((CY-78)*U),0)
    rgb=mix(rgb,A(38,14,3),np.clip(nd.gaussian_filter(np.roll(g,round(3*U),0),1.5*U)*(.3 if off else .7),0,1)*face); rgb=mix(rgb,OFF if off else ON,g)
    p=np.dstack([rgb*al[...,None],al*255]).astype(np.float32); q=[np.asarray(Image.fromarray(p[...,j]).resize((OUT,OUT),Image.LANCZOS)) for j in range(4)]      # premultiplied: no dark fringe
    a=np.clip(q[3],0,255); w=np.maximum(a,1)/255; return Image.fromarray(np.dstack([np.clip(q[j]/w,0,255) for j in range(3)]+[a]).astype('uint8'),'RGBA')
if __name__=='__main__':
    for n in('sound','music','vibrate','restart'):
        button(n).save(UI+f'bar_round_{n}.png')
        if n!='restart': button(n,True).save(UI+f'bar_round_{n}_off.png')
