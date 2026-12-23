# 星空カードのモックアップ用：今夜の月・惑星・明るい星の位置を計算して starry-data.js を作り、背景画像も用意する
import math, json, datetime as D
from PIL import Image
LAT,LON=37.92,139.04
JST=D.timezone(D.timedelta(hours=9))
r=math.radians; g=math.degrees
S=lambda x:math.sin(r(x)); C=lambda x:math.cos(r(x))
def dn(t): return (t-D.datetime(1999,12,31,tzinfo=D.timezone.utc)).total_seconds()/86400
def kep(M,e):
    E=M+g(e*S(M)*(1+e*C(M)))
    for _ in range(8): E-= (E-g(e*S(E))-M)/(1-e*C(E))
    return E
def orb(N,i,w,a,e,M):
    E=kep(M%360,e); x=a*(C(E)-e); y=a*math.sqrt(1-e*e)*S(E)
    v=g(math.atan2(y,x)); R=math.hypot(x,y); u=v+w
    return R*(C(N)*C(u)-S(N)*S(u)*C(i)),R*(S(N)*C(u)+C(N)*S(u)*C(i)),R*S(u)*S(i)
def sun(d): return orb(0,0,282.9404+4.70935e-5*d,1,0.016709-1.151e-9*d,356.0470+0.9856002585*d)
EL={'水星':(48.3313,3.24587e-5,7.0047,29.1241,1.01444e-5,.387098,.205635,168.6562,4.0923344368),
'金星':(76.6799,2.46590e-5,3.3946,54.8910,1.38374e-5,.723330,.006773,48.0052,1.6021302244),
'火星':(49.5574,2.11081e-5,1.8497,286.5016,2.92961e-5,1.523688,.093405,18.6021,.5240207766),
'木星':(100.4542,2.76854e-5,1.3030,273.8777,1.64505e-5,5.20256,.048498,19.8950,.0830853001),
'土星':(113.6634,2.38980e-5,2.4886,339.3939,2.97661e-5,9.55475,.055546,316.9670,.0334442282)}
def ecl(n,d):
    if n=='太陽': return sun(d)
    if n=='月':
        N=125.1228-.0529538083*d; w=318.0634+.1643573223*d; M=115.3654+13.0649929509*d
        x,y,z=orb(N,5.1454,w,60.2666,.0549,M); R=math.sqrt(x*x+y*y+z*z)
        lo=g(math.atan2(y,x)); la=g(math.asin(z/R))
        Ms=356.0470+.9856002585*d; Ls=Ms+282.9404+4.70935e-5*d; L=M+w+N; Dm=L-Ls; F=L-N
        lo+=-1.274*S(M-2*Dm)+.658*S(2*Dm)-.186*S(Ms)-.059*S(2*M-2*Dm)-.057*S(M-2*Dm+Ms)+.053*S(M+2*Dm)+.046*S(2*Dm-Ms)+.041*S(M-Ms)-.035*S(Dm)-.031*S(M+Ms)
        la+=-.173*S(F-2*Dm)-.055*S(M-F-2*Dm)-.046*S(M+F-2*Dm)+.033*S(F+2*Dm)
        return R*C(lo)*C(la),R*S(lo)*C(la),R*S(la)
    N,N1,i,w,w1,a,e,M,M1=EL[n]; p=orb(N+N1*d,i,w+w1*d,a,e,M+M1*d); s=sun(d)
    return tuple(a+b for a,b in zip(p,s))
def altaz_rd(ra,de,t):
    d=dn(t); ut=t.astimezone(D.timezone.utc); h=ut.hour+ut.minute/60
    Ls=356.0470+.9856002585*d+282.9404+4.70935e-5*d
    H=Ls+180+h*15+LON-ra
    al=g(math.asin(S(LAT)*S(de)+C(LAT)*C(de)*C(H)))
    az=g(math.atan2(S(H),C(H)*S(LAT)-math.tan(r(de))*C(LAT)))+180
    return al,az%360
def altaz(n,t):
    d=dn(t); x,y,z=ecl(n,d); ob=23.4393-3.563e-7*d
    y,z=y*C(ob)-z*S(ob),y*S(ob)+z*C(ob)
    al,az=altaz_rd(g(math.atan2(y,x)),g(math.atan2(z,math.hypot(x,y))),t)
    if n=='月': al-=.95*C(al)
    return al,az
def lon(n,t): x,y,_=ecl(n,dn(t)); return g(math.atan2(y,x))
base=D.datetime(2026,12,23,16,0,tzinfo=JST); T=[base+D.timedelta(minutes=m) for m in range(0,16*60)]
hm=lambda t:t.strftime('%H:%M')
def cross(n,h):
    a=[altaz(n,t)[0]>h for t in T]
    return [(hm(T[i]),'up' if a[i] else 'down') for i in range(1,len(T)) if a[i]!=a[i-1]]
out={'sun':cross('太陽',-.83),'dark':cross('太陽',-18),'bodies':{}}
now=base.replace(hour=21,minute=48)
for n in ['月','土星','木星','火星','金星','水星']:
    A=[altaz(n,t) for t in T]; k=max(range(len(A)),key=lambda i:A[i][0])
    out['bodies'][n]={'ev':cross(n,-.6),'max':[hm(T[k]),round(A[k][0])],'now':[round(v,1) for v in altaz(n,now)],'alt':[round(A[i][0],1) for i in range(0,len(A),10)]}
el=(lon('月',now)-lon('太陽',now))%360
out['moon']={'elong':round(el,1),'lit':round((1-math.cos(r(el)))/2*100)}
t=base-D.timedelta(days=20); p=None
while t<base+D.timedelta(days=3):
    e=(lon('月',t)-lon('太陽',t))%360
    if p is not None:
        if p>350 and e<10: out['moon']['new']=t.strftime('%m/%d %H:%M'); out['moon']['age']=round((now-t).total_seconds()/86400,1)
        if p<180<=e: out['moon']['full']=t.strftime('%m/%d %H:%M')
    p=e; t+=D.timedelta(minutes=10)
ST={'Bet':(88.79,7.41,.5),'Rig':(78.63,-8.20,.1),'Bel':(81.28,6.35,1.6),'Sai':(86.94,-9.67,2.1),'Aln':(85.19,-1.94,1.8),'Ani':(84.05,-1.20,1.7),'Min':(83.00,-.30,2.2),
'Sir':(101.29,-16.72,-1.4),'Mir':(95.67,-17.96,2),'Wez':(107.10,-26.39,1.8),'Adh':(104.66,-28.97,1.5),'Pro':(114.83,5.22,.4),'Gom':(111.79,8.29,2.9),
'Ald':(68.98,16.51,.9),'Eln':(81.57,28.61,1.7),'Zet':(84.41,21.14,3),'Gam':(64.95,15.63,3.6),'Cap':(79.17,46,.1),'Men':(89.88,44.95,1.9),'The':(89.93,37.21,2.6),'Iot':(74.25,33.17,2.7),
'Cas':(113.65,31.89,1.6),'Pol':(116.33,28.03,1.1),'Alh':(99.43,16.40,1.9),'Teb':(95.74,22.51,2.9),'Alc':(56.87,24.11,2.9),
'Ham':(31.79,23.46,2),'She':(28.66,20.81,2.6),'Dip':(10.90,-17.99,2),'Mek':(45.57,4.09,2.5),'Reg':(152.09,11.97,1.4),'Alg':(154.99,19.84,2.2),
'Alp':(2.10,29.09,2.1),'Mar':(346.19,15.21,2.5),'Sch':(345.94,28.08,2.4),'Agb':(3.31,15.18,2.8),'Arn':(83.18,-17.82,2.6),'Nih':(82.06,-20.76,2.8),'Zau':(59.51,-13.51,2.9),'Cur':(76.96,-5.09,2.8)}
out['stars']={k:[round(v,1) for v in altaz_rd(a,b,now)]+[m] for k,(a,b,m) in ST.items()}
open('starry-data.js','w',encoding='utf-8').write('const SKY='+json.dumps(out,ensure_ascii=False)+';')
for n,b in out['bodies'].items(): print(n,b['ev'],b['max'],b['now'])
print(out['sun'],out['dark'],out['moon'],{k:out['stars'][k] for k in('Bet','Sir')})
# 背景：画面写真から天気カードの中身と日付を消す（縁の色でなめらかに埋める）
def patch(im,x0,y0,x1,y1):
    p=im.load(); w=x1-x0; h=y1-y0
    L=[p[x0,y] for y in range(y0,y1+1)];R=[p[x1,y] for y in range(y0,y1+1)];U=[p[x,y0] for x in range(x0,x1+1)];B=[p[x,y1] for x in range(x0,x1+1)]
    for j in range(h+1):
        v=j/h
        for i in range(w+1):
            u=i/w
            p[x0+i,y0+j]=tuple(round((1-u)*L[j][c]+u*R[j][c]+(1-v)*U[i][c]+v*B[i][c]-((1-u)*(1-v)*L[0][c]+u*(1-v)*R[0][c]+(1-u)*v*L[h][c]+u*v*R[h][c])) for c in range(3))
for n in('night','day'):
    im=Image.open(f'../docs/images/aurora-{n}.png').convert('RGB')
    patch(im,122,512,930,700); patch(im,106,420,400,470); im.save(f'starry-base-{n}.png')
