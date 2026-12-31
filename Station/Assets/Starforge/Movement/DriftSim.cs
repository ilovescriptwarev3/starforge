using System; using System.Runtime.InteropServices;
/// Plain wrapper round the translated movement code. Units: centimetres, X forward, Y right, Z up (the original's axes).
public sealed unsafe partial class DriftSim : IDisposable
{
    public const int WorldSize=0x60, ConfigSize=0x1b8, PlayerSize=0x718, InputSize=0x198, StackSize=1<<19;
    byte* raw; public readonly byte* World, Config, Player, Input; readonly byte* scratch; readonly ulong* S; readonly ulong sp;
    double* mats; bool built;
    public DriftSim(double[] materialGrip, bool[] climb)
    {
        DriftCore.Init(); int n = WorldSize + ConfigSize + PlayerSize + InputSize + 0x800 + StackSize + 256; raw=(byte*)Marshal.AllocHGlobal(n); for(int i=0;i<n;i++) raw[i]=0;
        byte* p=(byte*)(((ulong)raw+63)&~63UL); byte* Take(int k){ var r=p; p+=(k+63)&~63; return r; }
        World=Take(WorldSize); Config=Take(ConfigSize); Player=Take(PlayerSize); Input=Take(InputSize); scratch=Take(0x400); S=(ulong*)Take(0x200); S[18]=(ulong)Take(0x100); sp=((ulong)Take(StackSize)+StackSize-0x100)&~15UL;
        int m=materialGrip.Length; mats=(double*)Marshal.AllocHGlobal(16*m); for(int i=0;i<m;i++){ mats[2*i]=materialGrip[i]; *(ulong*)(mats+2*i+1)=climb[i]?1UL:0UL; }
        ulong* w=(ulong*)World; w[3]=(ulong)mats; w[4]=w[5]=(ulong)(mats+2*m);
        double* q=(double*)Input; q[6]=1; q[13]=1; q[34]=1; *(short*)(Input+0xd8)=0x101; *(short*)(Input+0x180)=0x101;
    }
    public void AddTriangle(double ax,double ay,double az,double bx,double by,double bz,double cx,double cy,double cz,int material)
    { double* t=(double*)scratch; t[0]=ax;t[1]=ay;t[2]=az;t[3]=bx;t[4]=by;t[5]=bz;t[6]=cx;t[7]=cy;t[8]=cz; S[0]=(ulong)World;S[1]=(ulong)t;S[2]=(ulong)(t+3);S[3]=(ulong)(t+6);S[4]=(ulong)material;S[9]=sp; DriftCore.Add(S); }
    /// Room for exactly n triangles up front, so the list never doubles and copies itself while filling (0x68 bytes each).
    public void Reserve(int n){ ulong* w=(ulong*)World; if(w[0]!=0||n<=0) return; long b=(long)n*0x68; w[0]=w[1]=(ulong)Marshal.AllocHGlobal((IntPtr)b); w[2]=w[0]+(ulong)b; }
    public void Build(){ S[0]=(ulong)World;S[9]=sp; DriftCore.Build(S); built=true; }
    public void Reset(double x,double y,double z,double yaw){ double* t=(double*)scratch; t[0]=x;t[1]=y;t[2]=z; S[0]=(ulong)Player;S[1]=(ulong)t;S[9]=sp; ((double*)S)[10]=yaw; DriftCore.Reset(S); }
    /// Same sub-stepping as the original: at most 1/60 s per step, with the head's own movement shared between steps.
    public void Step(double dt)
    {
        if(!built) throw new InvalidOperationException("Build() first");
        double* q=(double*)Input; double a=q[0],b=q[1],c=q[2]; int n=Math.Max(1,(int)Math.Ceiling(dt*60-0.01)); q[0]=a/n;q[1]=b/n;q[2]=c/n;
        for(int i=0;i<n;i++){ S[0]=(ulong)Player;S[1]=(ulong)World;S[2]=(ulong)Config;S[3]=(ulong)Input;S[9]=sp; ((double*)S)[10]=dt/n; DriftCore.Step(S); }
        q[0]=a;q[1]=b;q[2]=c;
    }
    public double P(int off){ return *(double*)(Player+off); }
    public int Triangles{ get{ return (int)((((long*)World)[1]-((long*)World)[0])/0x68); } }
    void FreeWorld(){ ulong* w=(ulong*)World; foreach(int i in new[]{0,6,9}) if(w[i]!=0) Marshal.FreeHGlobal((IntPtr)(long)w[i]); for(int i=0;i<12;i++) w[i]=0; if(mats!=null) Marshal.FreeHGlobal((IntPtr)mats); mats=null; }
    /// Swap in another sim's collision without disturbing the player. The other sim is used up.
    public void TakeWorldFrom(DriftSim o){ FreeWorld(); ulong* a=(ulong*)World,b=(ulong*)o.World; for(int i=0;i<12;i++){ a[i]=b[i]; b[i]=0; } mats=o.mats; o.mats=null; built=true; RoomFrom(o); o.Dispose(); }
    public void Dispose(){ if(raw!=null){ FreeWorld(); Marshal.FreeHGlobal((IntPtr)raw); raw=null; } }
}
