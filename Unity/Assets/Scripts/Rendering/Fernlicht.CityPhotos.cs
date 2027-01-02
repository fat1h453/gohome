using UnityEngine;
using UnityEngine.Rendering;

// Die virtuelle Kamera sieht von hinter der Scheibe nach außen. Der asymmetrische
// Sichtkegel verläuft genau durch die vier Ecken, die horizontale UV-Achse kehrt sich um.
public sealed partial class Fernlicht
{
    const string DirtyKey = "fernlicht.photoBefore", CleanKey = "fernlicht.photoAfter";
    sealed class CityLens
    {
        public Camera eye;
        public RenderTexture image;
        public float next, updated;
        public readonly Plane[] planes = new Plane[6];
    }
    readonly CityLens[] glass = new CityLens[7];
    readonly CityLens shutter = new CityLens();
    readonly CityLens[] exposures = new CityLens[9];
    readonly CityLens liveFeed = new CityLens();
    void PrepareLiveFeed()
    {
        if (!Broadcasting) return;
        float now = Time.unscaledTime;
        int width = liteGraphics ? 192 : 384;
        if (liveFeed.image && liveFeed.image.width == width && now < liveFeed.next) return;
        liveFeed.next = now + 1 / Max(1, cfg.haulRefresh);
        Vector3 focus = HeroPoint + new Vector3(1.35f, 3.8f, 0), offset = new Vector3(5, 1, 10);
        Camera eye = OpenEye(liveFeed, width, focus + offset, -offset);
        eye.fieldOfView = 52;
        eye.farClipPlane = 65;
    }
    int exposureCount;
    Texture2D dirtyPrint, cleanPrint;
    Material printMat;
    MaterialPropertyBlock printBlock;
    Mesh printMesh;
    float approachTime, printAge;
    bool gasReady;
    bool Album => dirtyPrint && cleanPrint && bikeWashed;
    bool Approaching => !bikeWashed && approachTime > 0 && !dirtyPrint && !photoFailed;
    // Hinter dem Hallenrand bleiben auch bei kleiner Stadt 6 m für die Vergleichskamera.
    Vector3 WashOutside => CitySpot(-18,24) + Vector3.forward*(5f*CityScale+6f);
    Vector3 WashExit => CarFloor + WashOutside;
    Vector3 WashGlass => WashExit + new Vector3(cfg.washViewSide,cfg.washViewHeight,cfg.washViewAhead);
    Vector3 ComparisonEye => WashGlass + new Vector3(Max(5.9f,cfg.mirrorView+2.6f),cfg.washCameraLift,
        -Mathf.Clamp(4.3f+cfg.compareAngle*.053f,3.65f,4.85f));
    Vector3 HeldPicture => WashGlass + new Vector3(cfg.washPhotoSide,0,-cfg.washPhotoBack);
    bool Posted => Album && showClock<0 && printAge>=cfg.placeTime;
    Vector3 DisplaySlot(int i) => CarFloor+CitySpot(cfg.adStandX,cfg.adStandZ+(i%2==0?1.87f:-1.87f),1.52f+1.64f*(i/2));

    void WaiterGlass(Matrix4x4 body,out Vector3 centre,out Quaternion orientation,out Vector3 scale)
    {
        if (showClock<0)
        {
            centre=body.MultiplyPoint3x4(MirrorAt);
            orientation=body.rotation;
            scale=Vector3.Scale(body.lossyScale,new Vector3(cfg.waiterWidth,1,1));
            return;
        }
        Vector3 hand=body.MultiplyPoint3x4(MirrorAt-Vector3.up*.86f);
        scale=new Vector3(cfg.washGlassWidth,cfg.washGlassHigh,1);
        centre=hand+Vector3.up*(.86f*scale.y);
        orientation=Quaternion.identity;
        // Einfallswinkel = Ausfallswinkel. Das Gelenk dreht um den Griff.
        for(int j=0;j<3;j++)
        {
            Vector3 observer=(viewCamera.transform.position-centre).normalized;
            Vector3 subject=(WashExit+new Vector3(0,cfg.washAimHigh,cfg.washAimAhead)-centre).normalized;
            Vector3 normal=observer+subject;
            if (normal.sqrMagnitude>.001f) orientation=Quaternion.LookRotation(normal);
            centre=hand+orientation*Vector3.up*(.86f*scale.y);
        }
    }
    float PhotoScale => Max(.8f,cfg.vehicleScale);
    Vector3 PhotoEye => CarFloor+bikeAt+new Vector3(3.35f,1.63f,1.7f)*PhotoScale;
    CommandBuffer portraitDraw;
    bool photoPending, photoHasBike, photoFailed, drawingOwnBike;
    int photoAttempts;
    float photoRetryAt;

    // Die Aufnahme erhält nur die tatsächlich gezeichneten Teile des Bikes und seiner Insassen.
    // Ein eigener Zeichenpuffer verhindert, dass die Waschhalle die Kamera verdeckt.
    void PrepareCameraBotPortrait()
    {
        photoPending=false;
        if (photoFailed || Time.unscaledTime<photoRetryAt) return;
        bool before=Approaching && approachTime>=cfg.botApproach &&
            (bikeAt-CitySpot(-18,24)).sqrMagnitude<.01f && Abs(Mathf.DeltaAngle(bikeTurn,0))<1;
        bool after=bikeWashed && dirtyPrint && !cleanPrint && showClock>=0;
        if (!before && !after) return;
        Vector3 focus=CarFloor+bikeAt+Vector3.up*(1.09f*PhotoScale);
        var eye=OpenEye(shutter,512,PhotoEye,focus-PhotoEye);
        eye.nearClipPlane=.04f;
        eye.farClipPlane=12*PhotoScale;
        eye.fieldOfView=photoAttempts==0 ? 42f : 51f;
        eye.cullingMask=0;
        eye.renderingPath=RenderingPath.Forward;
        eye.backgroundColor=new Color(.32f,.49f,.59f);
        portraitDraw ??= new CommandBuffer { name="Camera bot portrait" };
        portraitDraw.Clear();
        if (photoAttempts>0)
        {
            // Ersatzweg für Geräte, auf denen das Kameraereignis kein Bild liefert.
            portraitDraw.SetRenderTarget(shutter.image);
            portraitDraw.ClearRenderTarget(true,true,eye.backgroundColor);
            portraitDraw.SetViewProjectionMatrices(eye.worldToCameraMatrix,
                GL.GetGPUProjectionMatrix(eye.projectionMatrix,true));
        }
        photoHasBike=false;
        photoPending=true;
    }

    void RecordPortrait(string id,Mesh model,Matrix4x4 matrix,Material material,MaterialPropertyBlock block)
    {
        if (!renderingPlayer && !friendFree && !drawingOwnBike) return;
        if (drawingOwnBike && (id=="bikeBody" || id=="bikeBody~")) photoHasBike=true;
        portraitDraw.DrawMesh(model,matrix,material,0,0,block);
    }

    static bool HasPhotoDetail(Texture2D shot)
    {
        var pixels=shot.GetPixels32();
        if (shot.width<8 || shot.height<8) return false;
        Color32 background=pixels[0];
        int lo=765,hi=0,detail=0,samples=0;
        for(int y=shot.height/4;y<shot.height*3/4;y+=3)
            for(int x=shot.width/4;x<shot.width*3/4;x+=3)
            {
                Color32 c=pixels[y*shot.width+x];
                int value=c.r+c.g+c.b;
                samples++;
                if (value>36 && Mathf.Abs(c.r-background.r)+Mathf.Abs(c.g-background.g)+
                    Mathf.Abs(c.b-background.b)>30) detail++;
                lo=Mathf.Min(lo,value);
                hi=Mathf.Max(hi,value);
            }
        return hi-lo>45 && detail>samples/50;
    }

    void FinishPortrait()
    {
        photoPending=false;
        Texture2D copy=null;
        Camera eye=shutter.eye;
        const CameraEvent stage=CameraEvent.AfterForwardOpaque;
        try
        {
            if (photoHasBike && shutter.image && shutter.image.IsCreated())
            {
                if (photoAttempts==0)
                {
                    eye.AddCommandBuffer(stage,portraitDraw);
                    try { eye.Render(); }
                    finally { eye.RemoveCommandBuffer(stage,portraitDraw); }
                }
                else Graphics.ExecuteCommandBuffer(portraitDraw);
                RenderTexture.active=shutter.image;
                copy=new Texture2D(shutter.image.width,shutter.image.height,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);
                copy.Apply(false,false);
                if (!HasPhotoDetail(copy)) { Destroy(copy); copy=null; }
            }
        }
        catch (System.Exception error)
        {
            if (copy) Destroy(copy);
            copy=null;
            Debug.LogWarning("Kamerabot: "+error.Message);
        }
        finally { portraitDraw.Clear(); }
        if (!copy)
        {
            photoRetryAt=Time.unscaledTime+.12f;
            if (++photoAttempts>=3)
            {
                photoFailed=true;
                Debug.LogWarning("Kamerabot: Kein verwertbares Bild. Waschstraße wird freigegeben.");
            }
            return;
        }
        photoAttempts=0;
        if (bikeWashed) cleanPrint=copy;
        else dirtyPrint=copy;
        Sound("cameraClick",cfg.botClick);
        if (flashes && !mild) flashWhite=Max(flashWhite,Sat(.45f*cfg.botFlash));
    }

    void StorePrint(string key, Texture2D picture)
    {
        if (picture && Album)
            PlayerPrefs.SetString(key, System.Convert.ToBase64String(picture.EncodeToJPG(90)));
        else PlayerPrefs.DeleteKey(key);
    }

    Texture2D ReadPrint(string key)
    {
        if (!bikeWashed || !PlayerPrefs.HasKey(key)) return null;
        var copy = new Texture2D(2,2,TextureFormat.RGB24,false);
        try
        {
            if (copy.LoadImage(System.Convert.FromBase64String(PlayerPrefs.GetString(key))) && HasPhotoDetail(copy)) return copy;
        }
        catch (System.FormatException) { Debug.LogWarning("Ungültiger Fotoabzug im Spielstand"); }
        Destroy(copy);
        return null;
    }

    void ClearPrints()
    {
        if (dirtyPrint) Destroy(dirtyPrint);
        if (cleanPrint) Destroy(cleanPrint);
        dirtyPrint = cleanPrint = null;
        approachTime = printAge = 0;
        photoPending=photoFailed=photoHasBike=false;
        photoAttempts=0;
        photoRetryAt=0;
        gasReady = false;
    }

    void ReleaseClub()
    {
        ClearPrints();
        ReleaseReflections();
        ReleaseEye(shutter);
        ReleaseEye(liveFeed);
        portraitDraw?.Release();
        portraitDraw=null;
        foreach (var lens in studio) ReleaseEye(lens);
        if (printMat) Destroy(printMat);
        if (printMesh) Destroy(printMesh);
        if (clubSong && clubSong.clip) Destroy(clubSong.clip);
    }

    CityLens seaLens;
    void ReleaseReflections()
    {
        Shader.SetGlobalFloat("_FernSeaOn",0);
        Shader.SetGlobalTexture("_FernSea",Texture2D.blackTexture);
        ReleaseEye(seaLens);
        seaLens=null;
        nextCityReflection=0;
        for(int i=0;i<glass.Length;i++)
        {
            ReleaseEye(glass[i]);
            glass[i]=null;
        }
        mirrorWeight=0;
        watchedMirror=-1;
    }

    // Die vorhandene zweite Ansicht zeichnet das Meer ohne rekursive Spiegelung.
    void PrepareSeaReflection()
    {
        const float water=-1f;
        Transform source=viewCamera.transform;
        Vector3 position=source.position;
        if (!planarMode || exposureCount!=0 || position.y<=water+.08f ||
            position.y>65 || characterEditorOpen || state!=StatePlaying) return;
        if (viewCamera.ViewportPointToRay(new Vector3(.5f,0,0)).direction.y>=0) return;
        // Nur in Küstennähe. Eine Aufnahme pro Bild, unabhängig von der Anzahl sichtbarer Wellen.
        Vector3 ahead=Vector3.ProjectOnPlane(source.forward,Vector3.up).normalized;
        bool coast=tide>.03f;
        for(int j=0;j<4 && !coast;j++)
        {
            Vector3 sample=position+ahead*(j*12);
            coast=H(sample.x,sample.z)<water+.9f;
        }
        if (!coast) return;
        position.y=2*water-position.y;
        Vector3 forward=Vector3.Reflect(source.forward,Vector3.up);
        Vector3 up=Vector3.Reflect(source.up,Vector3.up);
        seaLens ??= new CityLens();
        Camera eye=OpenEye(seaLens,liteGraphics?256:512,position,
            Mathf.Abs(forward.y)>.999f ? Vector3.forward : forward);
        eye.transform.rotation=Quaternion.LookRotation(forward,up);
        eye.fieldOfView=viewCamera.fieldOfView;
        eye.aspect=viewCamera.aspect;
        eye.nearClipPlane=.05f;
        eye.farClipPlane=130;
        eye.backgroundColor=Color.Lerp(new Color(.07f,.11f,.2f),
            new Color(.47f,.65f,.78f),ShownDaylight);
        seaLens.image.wrapMode=TextureWrapMode.Clamp;
        eye.ResetProjectionMatrix();
        Matrix4x4 view=eye.worldToCameraMatrix;
        Vector3 side=view.MultiplyVector(Vector3.up);
        Vector3 onPlane=view.MultiplyPoint3x4(new Vector3(0,water+.025f,0));
        eye.projectionMatrix=eye.CalculateObliqueMatrix(new Vector4(side.x,side.y,side.z,-Vector3.Dot(side,onPlane)));
        GeometryUtility.CalculateFrustumPlanes(eye,seaLens.planes);
        Shader.SetGlobalMatrix("_FernSeaVP",eye.projectionMatrix*view);
    }

    void ReleaseEye(CityLens lens)
    {
        if (lens == null) return;
        if (lens.eye)
        {
            lens.eye.targetTexture = null;
            Destroy(lens.eye.gameObject);
        }
        if (lens.image) { lens.image.Release(); Destroy(lens.image); }
    }

    Camera OpenEye(CityLens lens, int width, Vector3 pos, Vector3 front)
    {
        if (!lens.eye)
        {
            var obj = new GameObject("City reflection") { hideFlags = HideFlags.HideAndDontSave };
            lens.eye = obj.AddComponent<Camera>();
            lens.eye.enabled = false;
            lens.eye.allowHDR = false;
            lens.eye.allowMSAA = false;
            lens.eye.depthTextureMode = DepthTextureMode.None;
        }
        Camera eye = lens.eye;
        if (!lens.image || lens.image.width != width)
        {
            if (lens.image)
            {
                eye.targetTexture = null;
                lens.image.Release();
                Destroy(lens.image);
            }
            lens.image = new RenderTexture(width, Mathf.RoundToInt(width*11f/14), 24);
            lens.image.Create();
        }
        if (!lens.image.IsCreated()) lens.image.Create();
        eye.targetTexture = lens.image;
        eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(front));
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color(.46f,.68f,.81f);
        eye.useOcclusionCulling = false;
        eye.aspect = (float)width / lens.image.height;
        eye.ResetProjectionMatrix();
        if (lens!=studioEye && lens!=shutter) exposures[exposureCount++] = lens;
        return eye;
    }

    Vector3 mirrorFixation;
    float mirrorWeight, gazeClock=-10;
    int watchedMirror=-1;

    // Ein einziger Schnittpunkt in Weltkoordinaten, jeweils vom eigenen Hals- oder Augengelenk aus anvisiert.
    void SetMirrorFocus(int index,Vector3 point)
    {
        float dt=Mathf.Clamp(clock-gazeClock,0,.1f);
        if(clock<gazeClock || clock-gazeClock>.45f) mirrorWeight=0;
        gazeClock=clock;
        if(index>=0 && (index==watchedMirror || mirrorWeight<.02f))
        {
            mirrorFixation=watchedMirror==index && mirrorWeight>0
                ? Vector3.Lerp(mirrorFixation,point,Ease(23,dt)):point;
            watchedMirror=index;
            mirrorWeight=Mathf.MoveTowards(mirrorWeight,1,dt*5);
        }
        else
        {
            mirrorWeight=Mathf.MoveTowards(mirrorWeight,0,dt*6);
            if(mirrorWeight<=0) watchedMirror=-1;
        }
    }

    // Der gehaltene Spiegel hat Vorrang vor der Blickrichtung der Kamera.
    float GlassAttention => photoPending ? 1 : showClock>=0 ? Smooth01(Sat((showClock-.65f)/Max(.1f,cfg.washNotice-.65f))) : mirrorWeight;
    Vector3 GlassTarget => photoPending ? PhotoEye : showClock>=0 ? WashGlass : mirrorFixation;

    void MirrorHead(ref float yaw0,ref float pitch0)
    {
        float weight=GlassAttention;
        if(weight<=0 || !Mounted || bike!=Bike.City) return;
        Vector3 d=parent.inverse.MultiplyPoint3x4(GlassTarget)-HeadJoint;
        float turn=photoPending ? Atan2(d.x,d.z) : Mathf.Clamp(Atan2(d.x,d.z),-1.42f,1.42f);
        float tilt=Mathf.Clamp(-Atan2(d.y,Dist(d.x,d.z)),-.92f,.65f);
        yaw0=Lerp(yaw0,turn,weight);
        pitch0=Lerp(pitch0,tilt,weight);
    }

    struct MirrorShot
    {
        public Vector3 center;
        public Quaternion frame;
        public float w,h,dist;
        public bool visible;
    }
    readonly MirrorShot[] mirrorShots=new MirrorShot[7];
    readonly Plane[] mainMirrorPlanes=new Plane[6];
    float nextCityReflection;

    // Die Projektion und das Bild bleiben bis zum nächsten Zeitschlitz im Cache.
    void UpdateMirror(int index,float now,bool wash)
    {
        MirrorShot shot=mirrorShots[index];
        CityLens lens=glass[index] ??= new CityLens();
        int cap=wash ? 384 : liteGraphics ? 160 : 256;
        int pixels=Mathf.Clamp(Mathf.RoundToInt(cfg.glassPixels),128,cap);
        Vector3 normal=shot.frame*Vector3.forward;
        Vector3 pos=viewCamera.transform.position-2*shot.dist*normal;
        Camera eye=OpenEye(lens,pixels,pos,normal);
        eye.transform.rotation=shot.frame;
        Vector3 mid=eye.transform.InverseTransformPoint(shot.center);
        eye.nearClipPlane=shot.dist;
        eye.farClipPlane=shot.dist+Min(cfg.glassReach,wash ? 12f : 24f);
        eye.projectionMatrix=Matrix4x4.Frustum(mid.x-shot.w,mid.x+shot.w,mid.y-shot.h,mid.y+shot.h,
            eye.nearClipPlane,eye.farClipPlane);
        lens.updated=now;
        float rate=Min(cfg.glassRate,liteGraphics ? 15f : 30f);
        lens.next=now+1/Max(1,rate);
        nextCityReflection=lens.next;
    }

    void PrepareGlass()
    {
        exposureCount = 0;
        if (!InYard || bike != Bike.City || !barrierBroken || onDeck)
        {
            watchedMirror=-1;
            mirrorWeight=0;
            return;
        }
        Ray sight=viewCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));
        float closest=cfg.glassReach;
        int hitMirror=-1;
        Vector3 hitAt=Vector3.zero;
        PrepareCameraBotPortrait();
        PrepareLiveFeed();
        bool compare=showClock>=0;
        float now=Time.unscaledTime;
        int chosen=-1;
        float highest=float.NegativeInfinity;
        System.Array.Clear(mirrorShots,0,mirrorShots.Length);
        if (compare || cfg.glassOn>=.5f)
            GeometryUtility.CalculateFrustumPlanes(viewCamera,mainMirrorPlanes);
        for (int i=0;(compare || cfg.glassOn>=.5f) && i<glass.Length;i++)
        {
            bool hand=i==6, wash=hand && showClock>=0;
            Vector3 center, size;
            Quaternion frame;
            if (compare && !hand) continue;
            if (hand)
            {
                WaiterPose(CarFloor,out Vector3 at,out float turn);
                float breath = cfg.carBreath*Sin(clock*2.4f+330*1.7f);
                var body=Matrix4x4.TRS(at,Quaternion.Euler(0,turn,1.6f*breath),new Vector3(1,1+.02f*breath,1)*cfg.vehicleScale);
                WaiterGlass(body,out center,out frame,out size);
            }
            else
            {
                size=Vector3.one*CityScale;
                frame=Quaternion.Euler(0,MirrorTurn(i),0);
                center=MirrorWorld(i,CarFloor)+Vector3.up*(1.4f*CityScale);
            }
            Vector3 n=frame*Vector3.forward;
            float w = (hand ? .485f:1.4f)*size.x, h = (hand ? .635f:1.1f)*size.y;
            center += n*(.025f*size.z);
            Vector3 delta = viewCamera.transform.position-center;
            float dist = Vector3.Dot(delta,n);
            if (dist < .08f || delta.sqrMagnitude > Sq(cfg.glassReach) && !(wash && showClock>=0)) continue;
            Vector3 right=frame*Vector3.right*w, up=frame*Vector3.up*h;
            Vector3 extent=new Vector3(Abs(right.x)+Abs(up.x),Abs(right.y)+Abs(up.y),Abs(right.z)+Abs(up.z));
            if (!GeometryUtility.TestPlanesAABB(mainMirrorPlanes,new Bounds(center,2*extent+Vector3.one*.04f))) continue;
            float toward=Vector3.Dot(sight.direction,n);
            if (toward<-.001f)
            {
                float distance=Vector3.Dot(center-sight.origin,n)/toward;
                Vector3 point=sight.GetPoint(distance);
                Vector3 local=Quaternion.Inverse(frame)*(point-center);
                float u=local.x/w, v0=local.y/h;
                bool inside=hand?Sq(u*u*u)+Sq(v0*v0*v0)<=1:Abs(u)<=1 && Abs(v0)<=1;
                if(distance>0 && distance<closest && inside)
                {
                    closest=distance;
                    hitAt=point;
                    hitMirror=i;
                }
            }
            mirrorShots[i]=new MirrorShot{center=center,frame=frame,w=w,h=h,dist=dist,visible=true};
            if (!planarMode && !wash) continue;
            CityLens cached=glass[i];
            bool fresh=cached!=null && cached.image && cached.image.IsCreated();
            if (fresh && now+.0002f<cached.next) continue;
            // Die Wartezeit verhindert, dass ein entfernter Spiegel dauerhaft leer bleibt.
            float priority=(fresh ? now-cached.updated : 1f)+(hitMirror==i ? .12f : 0f)
                +.16f*Sat(w*h*10/Max(.01f,delta.sqrMagnitude));
            if (priority>highest) { highest=priority; chosen=i; }
        }
        // Bei niedriger Bildrate gelegentlich ein fehlendes Galeriemotiv vorziehen.
        bool studioTurn=studioWaiting && !compare && Time.frameCount%4==0;
        if (studioTurn) studioWaiting=false;
        if (!studioTurn && !photoPending && chosen>=0 && exposureCount==0 && (now+.0002f>=nextCityReflection ||
            compare && (glass[chosen]==null || !glass[chosen].image)))
            UpdateMirror(chosen,now,compare);
        for(int i=0;i<mirrorShots.Length;i++)
        {
            MirrorShot shot=mirrorShots[i];
            if (!shot.visible) continue;
            CityLens cached=glass[i];
            bool live=(planarMode || compare) && cached!=null && cached.image && cached.image.IsCreated()
                && now-cached.updated<Max(.65f,glass.Length/Max(1f,Min(cfg.glassRate,liteGraphics?15f:30f))+.2f);
            bool still=compare && !live && cleanPrint;
            Texture surface=live ? (Texture)cached.image : still ? (Texture)cleanPrint : Texture2D.whiteTexture;
            PrintQuad(surface,shot.center,shot.frame*Quaternion.Euler(0,180,0),
                (still?2:-2)*shot.w,2*shot.h,cfg.glassLight,i==6,!live && !still);
        }
        SetMirrorFocus(compare ? -1 : hitMirror,hitAt);
        for (int i=0;i<exposureCount;i++)
            GeometryUtility.CalculateFrustumPlanes(exposures[i].eye,exposures[i].planes);
    }

    void EchoMesh(Mesh mesh, Matrix4x4 matrix, Material material, MaterialPropertyBlock block)
    {
        if (exposureCount == 0) return;
        Bounds local=mesh.bounds;
        Vector3 e=local.extents;
        Vector3 span=new Vector3(
            Abs(matrix.m00)*e.x+Abs(matrix.m01)*e.y+Abs(matrix.m02)*e.z,
            Abs(matrix.m10)*e.x+Abs(matrix.m11)*e.y+Abs(matrix.m12)*e.z,
            Abs(matrix.m20)*e.x+Abs(matrix.m21)*e.y+Abs(matrix.m22)*e.z);
        Bounds world=new Bounds(matrix.MultiplyPoint3x4(local.center),2*span+Vector3.one*.2f);
        for (int i=0;i<exposureCount;i++)
            if (mesh==weatherMesh || GeometryUtility.TestPlanesAABB(exposures[i].planes,world))
                Graphics.DrawMesh(mesh,matrix,material,0,exposures[i].eye,0,block,false,false);
    }

    void ExposeCity()
    {
        RenderTexture previous = RenderTexture.active;
        try
        {
            if (photoPending) FinishPortrait();
            for (int i=0;i<exposureCount;i++)
            {
                CityLens lens = exposures[i];
                lens.eye.Render();
                if (lens==seaLens)
                {
                    Shader.SetGlobalTexture("_FernSea",lens.image);
                    Shader.SetGlobalFloat("_FernSeaOn",1);
                }
            }
        }
        finally { RenderTexture.active = previous; exposureCount = 0; }
    }

    void PrintQuad(Texture image, Vector3 p, Quaternion q, float w, float h, float gain=1, bool oval=false, bool normalGlass=false)
    {
        if (!image) return;
        if (!printMesh)
        {
            printMesh = new Mesh();
            printMesh.vertices = new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
            printMesh.uv = new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            printMesh.triangles = new[]{0,2,1,0,3,2};
            printBlock = new MaterialPropertyBlock();
            printMat = new Material(Resources.Load<Shader>("ClubPrint"));
        }
        printBlock.SetTexture("_MainTex",image);
        printBlock.SetFloat("_Gain",gain);
        printBlock.SetFloat("_Oval",oval?1:0);
        printBlock.SetFloat("_NormalGlass",normalGlass?1:0);
        Graphics.DrawMesh(printMesh,Matrix4x4.TRS(p,q,new Vector3(w,h,1)),printMat,0,viewCamera,0,printBlock,false,false);
    }

    // Die Werbung der anderen Gäste verwendet zweimal denselben Abzug.
    // Pro Bild entsteht höchstens ein neues Motiv, anschließend bleiben alle im Cache.
    readonly CityLens[] studio = new CityLens[6];
    CityLens studioEye;
    int studioFrame=-1;
    bool studioWaiting;

    RenderTexture LuxuryPhoto(int index)
    {
        index %= luxuryShots.Length;
        CityLens lens=studio[index] ??= new CityLens();
        if (lens.image && lens.image.IsCreated()) return lens.image;
        if (photoPending || (studioFrame==Time.frameCount && Application.isPlaying)) return null;
        if (exposureCount>0)
        {
            studioWaiting=true;
            return null;
        }
        string id=luxuryShots[index];
        if (!meshes.TryGetValue(id,out Mesh model)) return null;
        studioFrame=Time.frameCount;
        studioEye=lens;
        Vector3 center=CarFloor+CitySpot(-20,25,5);
        Camera eye=OpenEye(lens,256,center+new Vector3(0,1.3f,-5),new Vector3(0,-1.3f,5));
        eye.orthographic=true;
        eye.orthographicSize=1.25f;
        eye.nearClipPlane=.1f;
        eye.farClipPlane=12;
        eye.backgroundColor=new Color(.25f,.19f,.37f);
        Quaternion q=Quaternion.Euler(0,122,0);
        float scale=2.95f/Max(.01f,model.bounds.size.magnitude);
        Matrix4x4 mat=Matrix4x4.TRS(center-q*model.bounds.center*scale,q,Vector3.one*scale);
        eye.cullingMask=0;
        eye.renderingPath=RenderingPath.Forward;
        RenderTexture lastTarget=RenderTexture.active;
        var draw=new CommandBuffer {name="Gallery portrait"};
        try
        {
            draw.DrawMesh(model,mat,materials[0],0,0);
            eye.AddCommandBuffer(CameraEvent.AfterForwardOpaque,draw);
            eye.Render();
        }
        finally
        {
            eye.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque,draw);
            draw.Release();
            studioEye=null;
            RenderTexture.active=lastTarget;
        }
        return lens.image;
    }

    Vector2 AdSite(int i) => new Vector2(i%2==0 ? cfg.adSide : -cfg.adSide, cfg.adStart+cfg.adGap*i);

    // Der dunkle Bildtraeger muss hinter der Goldkante liegen. Je nach
    // Modellversion zeigt die Vorderseite des Rahmens nach +Z oder -Z.
    Vector3 DrawPrintFrame(Vector3 center, Quaternion face, float width, float height)
    {
        Bounds bounds = meshes["clubFrame"].bounds;
        bool reversed = bounds.center.z < 0;
        Quaternion frame = reversed ? face * Quaternion.Euler(0, 180, 0) : face;
        ExtraPiece("clubFrame", center, frame, new Vector3(width, height, 1));
        float depth = reversed ? bounds.max.z : -bounds.min.z;
        return center + face * Vector3.back * (depth + .012f);
    }

    void PhotoPair(Vector3 p, Quaternion q, float width, int sample=-1, float gain=1)
    {
        float h = width*.4f;
        Texture stock=sample<0 ? null : LuxuryPhoto(sample);
        if (sample>=0 && !stock) return;
        Vector3 surface = DrawPrintFrame(p, q, width, h);
        for (int side=-1;side<=1;side+=2)
        {
            Vector3 slot = surface + q * Vector3.right * (side * width * .25f);
            if (sample<0) PrintQuad(side<0?dirtyPrint:cleanPrint,slot,q,width*.485f,h,gain);
            else
            {
                PrintQuad(stock,slot,q,width*.485f,h);
            }
        }
    }
    static readonly string[] luxuryShots = {"luxLimo","newsHeli","sportCar","airliner","superCar","zeppelin"};
    void CarryPrint(Vector3 picture,Quaternion face,float width,float unfold)
    {
        float height=Lerp(width*.786f,width*.4f,unfold);
        float left=width*(1-.5f*unfold);
        Vector3 surface = DrawPrintFrame(picture, face, width, height);
        PrintQuad(dirtyPrint, surface + face * Vector3.right * ((left - width) * .5f), face, left * .984f, height);
        if (unfold>.001f)
            PrintQuad(cleanPrint, surface + face * Vector3.right * (left * .5f), face, (width - left) * .984f, height);
        Vector3 bot=picture+Vector3.up*(height*.55f+.27f);
        ExtraPiece("clubCam",bot,face*Quaternion.Euler(0,180,0),Vector3.one);
    }

    void DrawPhotoShow(Vector3 floor)
    {
        if (bike!=Bike.City || onDeck) return;
        Quaternion road=Quaternion.Euler(0,-90,0);
        Vector3 podium=DisplaySlot(0);
        float width=3.35f*CityScale;
        if ((WashExit-viewCamera.transform.position).sqrMagnitude<6400)
        {
            ExtraPiece("clubPlinth",floor+CitySpot(cfg.adStandX,cfg.adStandZ),road,new Vector3(7.23f,1,1)*CityScale);
            for (int i=0;i<Whole(cfg.galleryCount);i++)
            {
                Vector3 slot=DisplaySlot(i);
                ExtraPiece("clubPlinth",new Vector3(slot.x,floor.y,slot.z)-road*Vector3.back*.21f,road,
                    new Vector3(.73f,(slot.y-floor.y)*.93f,.62f));
                if (i==0 && !Posted && (bikeWashed || dirtyPrint || photoFailed || approachTime>0)) continue;
                PhotoPair(slot,road,width,i==0 && Posted?-1:i);
            }
            if (Approaching || washClock>0 || photoPending)
            {
                float t=Sat(approachTime/cfg.botApproach);
                Vector3 bot=PhotoEye+Vector3.up*(2.25f*(1-t)+(mild?0:.075f*Sin(clock*4)));
                ExtraPiece("clubCam",bot,Quaternion.LookRotation(floor+bikeAt+Vector3.up-bot),Vector3.one);
            }
            if (dirtyPrint && (showClock>=0 || Album && !Posted))
            {
                float travel=showClock>=0?0:Sat(printAge/cfg.placeTime);
                float join=showClock>=0?Smooth01(Sat(showClock/1.15f)):1;
                float bob=mild?0:.047f*Sin(clock*3);
                Vector3 from=HeldPicture+Vector3.up*bob;
                Quaternion face=Quaternion.LookRotation(from-ComparisonEye);
                Vector3 p=Vector3.Lerp(PhotoEye-Vector3.up*.67f,from,join);
                if (join<1) p+=Vector3.up*(Sin(join*Mathf.PI)*1.08f);
                // Zuerst über den Ausgang steigen, über das Dach fliegen und die Collage absenken.
                float rise=Smooth01(Sat(travel/.28f)), cross=Smooth01(Sat((travel-.23f)/.54f));
                float lower=Smooth01(Sat((travel-.75f)/.25f));
                Vector3 aerial=Vector3.Lerp(p,podium,cross);
                aerial.y=floor.y+9.4f*CityScale+1.8f;
                p=Vector3.Lerp(Vector3.Lerp(p,aerial,rise),podium,lower);
                float fold=Smooth01(Sat((travel-.12f)/.5f));
                CarryPrint(p,Quaternion.Slerp(face,road,cross),Lerp(cfg.photoSize,width,fold),fold);
            }
            if (Posted && printAge<cfg.placeTime+1.3f)
            {
                float up=Sat((printAge-cfg.placeTime)/1.3f);
                ExtraPiece("clubCam",podium+Vector3.up*(width*.22f+.27f+up*up*13),Quaternion.Euler(0,90,0),Vector3.one*(1-Smooth01(up)));
            }
        }
        if (!Posted && !Broadcasting) return;
        for (int i=0;i<Whole(cfg.adCount);i++)
        {
            Vector2 site=AdSite(i);
            Vector3 p=floor+CitySpot(site.x,site.y,cfg.adHeight);
            if ((p-viewCamera.transform.position).sqrMagnitude>4900) continue;
            float side=cfg.adWidth*CityScale;
            ExtraPiece("clubPlinth",floor+CitySpot(site.x,site.y),Quaternion.identity,
                new Vector3(1.65f,cfg.adHeight,1.65f)*CityScale);
            for (int face=0; face<4; face++)
            {
                Quaternion turn=Quaternion.Euler(0,face*90,0);
                Vector3 panel=p+turn*Vector3.back*(side*.54f);
                if (Broadcasting)
                    PrintQuad(liveFeed.image,panel,turn,side,side*.78f,cfg.adLight);
                else PhotoPair(panel,turn,side,-1,cfg.adLight);
            }
        }
    }
}
