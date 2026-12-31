import numpy as np
def dxt5(b,w,h):
    """raw DXT5 -> h,w,4 uint8"""
    d=np.frombuffer(b,'u1').reshape(-1,16)[:(w//4)*(h//4)]; n=len(d); a0,a1=d[:,0].astype('i4'),d[:,1].astype('i4'); bits=np.zeros(n,'u8')
    for i in range(6): bits|=d[:,2+i].astype('u8')<<np.uint64(8*i)
    pal=np.zeros((n,8),'f4'); pal[:,0]=a0; pal[:,1]=a1; g=a0>a1
    for i in range(1,7): pal[:,i+1]=np.where(g,((7-i)*a0+i*a1)/7,pal[:,i+1])
    for i in range(1,5): pal[:,i+1]=np.where(g,pal[:,i+1],((5-i)*a0+i*a1)/5)
    pal[:,7]=np.where(g,pal[:,7],255); ix=np.stack([(bits>>np.uint64(3*i))&np.uint64(7) for i in range(16)],1).astype('i4'); A=np.take_along_axis(pal,ix,1)
    c=d[:,8:12].copy().view('<u2'); f=lambda v:np.stack([(v>>11)*255/31,((v>>5)&63)*255/63,(v&31)*255/31],1).astype('f4'); c0,c1=f(c[:,0]),f(c[:,1]); P=np.stack([c0,c1,(2*c0+c1)/3,(c0+2*c1)/3],1); cb=d[:,12:16].copy().view('<u4')[:,0]; ci=np.stack([(cb>>(2*i))&3 for i in range(16)],1)
    C=P[np.arange(n)[:,None],ci]; o=np.concatenate([C,A[...,None]],2).reshape(h//4,w//4,4,4,4).transpose(0,2,1,3,4).reshape(h,w,4); return (o+.5).astype('u1')
