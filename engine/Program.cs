using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using System.Numerics;

namespace Lostshard.Engine;

internal static class Program
{
    private static void Main()
    {
        var options = WindowOptions.Default;
        options.Title = "Lostshard: Conflict";
        options.Size = new Vector2D<int>(1280, 720);
        options.VSync = true;
        options.API = new GraphicsAPI(ContextAPI.OpenGL, ContextProfile.Core, ContextFlags.Default, new APIVersion(3, 3));
        using var game = new GameWindow(Window.Create(options));
        game.Run();
    }
}

internal sealed class GameWindow(IWindow window) : IDisposable
{
    private GL? gl;
    private IInputContext? input;
    private IKeyboard? keyboard;
    private uint vao, vbo, program, skyVao, skyProgram, shadowFbo, shadowDepth, shadowProgram;
    private int viewLocation, projectionLocation, modelLocation, cameraLocation, sunLocation, timeLocation, skyTimeLocation;
    private int useTextureLocation, textureLocation, alphaLocation, flameLocation, firePassLocation, speciesLocation, gaitLocation;
    private int lightMatrixLocation, shadowSamplerLocation, depthViewLocation, depthProjectionLocation, depthModelLocation;
    private float yaw, walkZ, walkX;
    private readonly SceneGeometry scene = new();
    private readonly List<ObjCharacter> characters = [];

    public void Run()
    {
        window.Load += Load;
        window.Render += Render;
        window.Resize += Resize;
        window.Closing += Close;
        window.Run();
    }

    private void Load()
    {
        gl = GL.GetApi(window);
        input = window.CreateInput();
        keyboard = input.Keyboards.FirstOrDefault();
        gl.Enable(EnableCap.DepthTest);
        scene.BuildReferenceValley();
        characters.AddRange([new ObjCharacter(gl, "ragdoll"), new ObjCharacter(gl, "flame-skull"),
            new ObjCharacter(gl, "lizard"), new ObjCharacter(gl, "ghost")]);
        SetupWorld();
        SetupSky();
        SetupShadows();
        Console.WriteLine("Lostshard custom renderer initialized.");
    }

    private void Resize(Vector2D<int> size) => gl?.Viewport(0, 0, (uint)size.X, (uint)size.Y);

    private unsafe void Render(double delta)
    {
        if (gl is null) return;
        var dt = (float)Math.Clamp(delta, 0, 0.05);
        if (keyboard is { } keys)
        {
            if (keys.IsKeyPressed(Key.Left)) yaw -= dt * 1.5f;
            if (keys.IsKeyPressed(Key.Right)) yaw += dt * 1.5f;
            var speed = keys.IsKeyPressed(Key.ShiftLeft) ? 8f : 5f;
            if (keys.IsKeyPressed(Key.W)) walkZ += dt * speed;
            if (keys.IsKeyPressed(Key.S)) walkZ -= dt * speed;
            if (keys.IsKeyPressed(Key.D)) walkX += dt * speed;
            if (keys.IsKeyPressed(Key.A)) walkX -= dt * speed;
        }

        var aspect = Math.Max(1, window.Size.X) / (float)Math.Max(1, window.Size.Y);
        var eye = new Vector3(MathF.Sin(yaw) * walkZ + MathF.Cos(yaw) * walkX,
            3.0f, -9.0f + MathF.Cos(yaw) * walkZ - MathF.Sin(yaw) * walkX);
        var look = eye + Vector3.Normalize(new Vector3(MathF.Sin(yaw), -0.055f, MathF.Cos(yaw)));
        var view = Matrix4x4.CreateLookAt(eye, look, Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, aspect, 0.08f, 180f);

        var lightDirection = Vector3.Normalize(new Vector3(0.38f, 1.0f, 0.46f));
        var shadowCenter = new Vector3(0, 0, 31);
        var lightView = Matrix4x4.CreateLookAt(shadowCenter + lightDirection * 73f, shadowCenter, Vector3.UnitY);
        var lightProjection = Matrix4x4.CreateOrthographic(112f, 112f, 1f, 150f);
        var lightMatrix = lightView * lightProjection;

        gl.BindFramebuffer(FramebufferTarget.Framebuffer, shadowFbo);
        gl.Viewport(0, 0, 2048, 2048);
        gl.Clear(ClearBufferMask.DepthBufferBit);
        gl.UseProgram(shadowProgram);
        gl.UniformMatrix4(depthViewLocation, 1, false, (float*)&lightView);
        gl.UniformMatrix4(depthProjectionLocation, 1, false, (float*)&lightProjection);
        var identity = Matrix4x4.Identity;
        gl.UniformMatrix4(depthModelLocation, 1, false, (float*)&identity);
        gl.BindVertexArray(vao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, scene.VertexCount);
        for (var i = 0; i < characters.Count; i++)
        {
            var model = CharacterTransform(i);
            gl.UniformMatrix4(depthModelLocation, 1, false, (float*)&model);
            gl.BindVertexArray(characters[i].VertexArray);
            gl.DrawArrays(PrimitiveType.Triangles, 0, characters[i].VertexCount);
        }

        gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        gl.Viewport(0, 0, (uint)window.Size.X, (uint)window.Size.Y);
        gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        gl.Disable(EnableCap.DepthTest);
        gl.UseProgram(skyProgram);
        gl.Uniform1(skyTimeLocation, (float)window.Time);
        gl.BindVertexArray(skyVao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, 3);
        gl.Enable(EnableCap.DepthTest);
        gl.UseProgram(program);
        gl.UniformMatrix4(lightMatrixLocation, 1, false, (float*)&lightMatrix);
        gl.ActiveTexture(TextureUnit.Texture1);
        gl.BindTexture(TextureTarget.Texture2D, shadowDepth);
        gl.Uniform1(shadowSamplerLocation, 1);
        gl.ActiveTexture(TextureUnit.Texture0);
        gl.UniformMatrix4(viewLocation, 1, false, (float*)&view);
        gl.UniformMatrix4(projectionLocation, 1, false, (float*)&projection);
        gl.Uniform3(cameraLocation, eye.X, eye.Y, eye.Z);
        var sun = lightDirection;
        gl.Uniform3(sunLocation, sun.X, sun.Y, sun.Z);
        gl.Uniform1(timeLocation, (float)window.Time);
        gl.UniformMatrix4(modelLocation, 1, false, (float*)&identity);
        gl.Uniform1(useTextureLocation, 0);
        gl.Uniform1(alphaLocation, 1f);
        gl.Uniform1(flameLocation, 0);
        gl.Uniform1(firePassLocation, 0);
        gl.Uniform1(speciesLocation, -1);
        gl.Uniform1(gaitLocation, 0f);
        gl.BindVertexArray(vao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, scene.VertexCount);
        gl.ActiveTexture(TextureUnit.Texture0);
        gl.Uniform1(textureLocation, 0);
        gl.Uniform1(useTextureLocation, 1);
        gl.Uniform1(firePassLocation, 0);
        gl.Enable(EnableCap.Blend);
        gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        gl.DepthMask(false);
        for (var i = 0; i < characters.Count; i++)
        {
            var model = CharacterTransform(i);
            gl.UniformMatrix4(modelLocation, 1, false, (float*)&model);
            gl.Uniform1(alphaLocation, i == 3 ? 0.62f : 1f);
            gl.Uniform1(flameLocation, i == 1 ? 1 : 0);
            gl.Uniform1(speciesLocation, i);
            gl.Uniform1(gaitLocation, 0.64f);
            gl.BindTexture(TextureTarget.Texture2D, characters[i].Texture);
            gl.BindVertexArray(characters[i].VertexArray);
            gl.DrawArrays(PrimitiveType.Triangles, 0, characters[i].VertexCount);
        }
        gl.Uniform1(firePassLocation, 1);
        for (var i = 0; i < characters.Count; i++)
        {
            if (i != 1) continue;
            var model = CharacterTransform(i);
            gl.UniformMatrix4(modelLocation, 1, false, (float*)&model);
            gl.Uniform1(alphaLocation, 0.58f);
            gl.Uniform1(flameLocation, 1);
            gl.Uniform1(speciesLocation, i);
            gl.Uniform1(gaitLocation, 0.24f);
            gl.BindTexture(TextureTarget.Texture2D, characters[i].Texture);
            gl.BindVertexArray(characters[i].VertexArray);
            gl.DrawArrays(PrimitiveType.Triangles, 0, characters[i].VertexCount);
        }
        gl.DepthMask(true);
        gl.Disable(EnableCap.Blend);
        gl.Uniform1(flameLocation, 0);
        gl.Uniform1(firePassLocation, 0);
    }

    private static float SceneHeight(float x, float z) =>
        MathF.Sin(x * 0.13f + z * 0.035f) * 0.55f + MathF.Sin(z * 0.12f - x * 0.05f) * 0.38f;

    private static Matrix4x4 CharacterTransform(int i)
    {
        // Stage the four supplied meshes as the foreground cast in the reference image.
        // The current preview had them ten metres from the camera, where their details
        // and silhouettes were too small to judge.
        var x = 4.50f - i * 3.00f;
        var z = -1.8f + (i % 2) * 0.10f;
        var size = i switch { 1 => 2.10f, 2 => 1.95f, 3 => 1.80f, _ => 1.85f };
        // Meshy exports do not share a consistent forward axis.
        var facing = i switch { 2 => MathF.PI / 2, 3 => MathF.PI, _ => MathF.PI };
        return Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(facing) *
               Matrix4x4.CreateTranslation(x, SceneHeight(x, z), z);
    }

    private unsafe void SetupWorld()
    {
        var api = gl!;
        var vertexShader = Compile(ShaderType.VertexShader, WorldVertex);
        var fragmentShader = Compile(ShaderType.FragmentShader, WorldFragment);
        program = Link(vertexShader, fragmentShader);
        api.DeleteShader(vertexShader); api.DeleteShader(fragmentShader);
        viewLocation = api.GetUniformLocation(program, "uView");
        projectionLocation = api.GetUniformLocation(program, "uProjection");
        modelLocation = api.GetUniformLocation(program, "uModel");
        cameraLocation = api.GetUniformLocation(program, "uCamera");
        sunLocation = api.GetUniformLocation(program, "uSunDirection");
        timeLocation = api.GetUniformLocation(program, "uTime");
        useTextureLocation = api.GetUniformLocation(program, "uUseTexture");
        textureLocation = api.GetUniformLocation(program, "uTexture");
        alphaLocation = api.GetUniformLocation(program, "uAlpha");
        flameLocation = api.GetUniformLocation(program, "uFlame");
        firePassLocation = api.GetUniformLocation(program, "uFirePass");
        speciesLocation = api.GetUniformLocation(program, "uSpecies");
        gaitLocation = api.GetUniformLocation(program, "uGait");
        lightMatrixLocation = api.GetUniformLocation(program, "uLightMatrix");
        shadowSamplerLocation = api.GetUniformLocation(program, "uShadowMap");
        vao = api.GenVertexArray(); api.BindVertexArray(vao);
        vbo = api.GenBuffer(); api.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
        var data = scene.Vertices;
        fixed (float* pointer = data)
            api.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(data.Length * sizeof(float)), pointer, BufferUsageARB.StaticDraw);
        var stride = 9 * sizeof(float);
        api.EnableVertexAttribArray(0); api.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)stride, (void*)0);
        api.EnableVertexAttribArray(1); api.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, (uint)stride, (void*)(3 * sizeof(float)));
        api.EnableVertexAttribArray(2); api.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, (uint)stride, (void*)(6 * sizeof(float)));
    }

    private void SetupSky()
    {
        var vertexShader = Compile(ShaderType.VertexShader, SkyVertex);
        var fragmentShader = Compile(ShaderType.FragmentShader, SkyFragment);
        skyProgram = Link(vertexShader, fragmentShader);
        gl!.DeleteShader(vertexShader); gl.DeleteShader(fragmentShader);
        skyTimeLocation = gl.GetUniformLocation(skyProgram, "uTime");
        skyVao = gl.GenVertexArray();
    }

    private unsafe void SetupShadows()
    {
        var api = gl!;
        var vertex = Compile(ShaderType.VertexShader, ShadowVertex);
        var fragment = Compile(ShaderType.FragmentShader, ShadowFragment);
        shadowProgram = Link(vertex, fragment);
        api.DeleteShader(vertex); api.DeleteShader(fragment);
        depthViewLocation = api.GetUniformLocation(shadowProgram, "uLightView");
        depthProjectionLocation = api.GetUniformLocation(shadowProgram, "uLightProjection");
        depthModelLocation = api.GetUniformLocation(shadowProgram, "uModel");

        shadowDepth = api.GenTexture();
        api.BindTexture(TextureTarget.Texture2D, shadowDepth);
        api.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.DepthComponent24, 2048, 2048, 0,
            Silk.NET.OpenGL.PixelFormat.DepthComponent, PixelType.UnsignedInt, null);
        api.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.Linear);
        api.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);
        api.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.ClampToEdge);
        api.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.ClampToEdge);
        shadowFbo = api.GenFramebuffer();
        api.BindFramebuffer(FramebufferTarget.Framebuffer, shadowFbo);
        api.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment,
            TextureTarget.Texture2D, shadowDepth, 0);
        api.DrawBuffer(GLEnum.None); api.ReadBuffer(GLEnum.None);
        if (api.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != GLEnum.FramebufferComplete)
            throw new InvalidOperationException("Could not create the world shadow map.");
        api.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    private uint Compile(ShaderType type, string source)
    {
        var shader = gl!.CreateShader(type);
        gl.ShaderSource(shader, source);
        gl.CompileShader(shader);
        var log = gl.GetShaderInfoLog(shader);
        if (!string.IsNullOrWhiteSpace(log)) throw new InvalidOperationException($"{type}: {log}");
        return shader;
    }

    private uint Link(uint vertexShader, uint fragmentShader)
    {
        var linked = gl!.CreateProgram();
        gl.AttachShader(linked, vertexShader); gl.AttachShader(linked, fragmentShader); gl.LinkProgram(linked);
        var log = gl.GetProgramInfoLog(linked);
        if (!string.IsNullOrWhiteSpace(log)) throw new InvalidOperationException($"World shader: {log}");
        return linked;
    }

    private const string WorldVertex = """
        #version 330 core
        layout(location=0) in vec3 aPosition;
        layout(location=1) in vec3 aNormal;
        layout(location=2) in vec3 aColor;
        layout(location=3) in vec2 aUv;
        uniform mat4 uView;
        uniform mat4 uProjection;
        uniform mat4 uModel;
        uniform mat4 uLightMatrix;
        uniform sampler2D uTexture;
        uniform int uFlame;
        uniform int uSpecies;
        uniform float uGait;
        uniform float uTime;
        out vec3 vPosition;
        out vec3 vNormal;
        out vec3 vColor;
        out vec2 vUv;
        out vec4 vLightPosition;
        out float vLocalY;
        vec3 bendX(vec3 p, vec3 pivot, float angle){ vec3 r=p-pivot; float c=cos(angle), s=sin(angle); return pivot+vec3(r.x,c*r.y-s*r.z,s*r.y+c*r.z); }
        void main(){
          vec3 local=aPosition;
          // The supplied OBJ exports have no bones. Use narrow, lower-body masks to
          // articulate the authored limbs without deforming the doll's face or ribs.
          float side=sign(local.x);
          float arm=smoothstep(0.28,0.45,abs(local.x))*smoothstep(0.34,0.46,local.y)*(1.0-smoothstep(0.63,0.75,local.y));
          float leg=smoothstep(0.12,0.25,abs(local.x))*(1.0-smoothstep(0.16,0.31,local.y));
          float beat=uTime*6.5;
          if(uSpecies==0){
            float head=smoothstep(0.72,0.91,local.y);
            local.xz*=1.0+0.20*head;
            local.y=mix(local.y,0.76+(local.y-0.76)*1.16,head);
          }
          if(uSpecies!=3){
            local=mix(local,bendX(local,vec3(side*0.30,0.61,0.0),sin(beat+side*3.14159)*uGait*0.52),arm);
            local=mix(local,bendX(local,vec3(side*0.13,0.28,0.0),sin(beat+side*3.14159+3.14159)*uGait*0.62),leg);
          }
          local.y+=sin(uTime*2.8)*0.008;
          if(uSpecies==0) local.x+=sin(uTime*1.45)*0.008;
          if(uSpecies==1) local.y+=sin(uTime*5.1)*0.006;
          if(uSpecies==2){
            float tail=smoothstep(0.10,0.30,-local.z)*(1.0-smoothstep(0.52,0.72,local.y));
            local.x+=sin(uTime*3.3+local.z*7.0)*0.070*tail;
          }
          if(uSpecies==3){ local.x+=sin(uTime*1.8+local.y*2.0)*0.018; }
          vec4 world=uModel*vec4(local,1.0);
          if(uSpecies==3) world.y+=sin(uTime*2.3)*0.07;
          vPosition=world.xyz; vNormal=mat3(uModel)*aNormal; vColor=aColor; vUv=aUv; vLocalY=local.y;
          vLightPosition=uLightMatrix*world;
          gl_Position=uProjection*uView*world;
        }
        """;

    private const string WorldFragment = """
        #version 330 core
        in vec3 vPosition;
        in vec3 vNormal;
        in vec3 vColor;
        in vec2 vUv;
        in vec4 vLightPosition;
        in float vLocalY;
        uniform vec3 uCamera;
        uniform vec3 uSunDirection;
        uniform float uTime;
        uniform int uUseTexture;
        uniform sampler2D uTexture;
        uniform sampler2D uShadowMap;
        uniform mat4 uLightMatrix;
        uniform float uAlpha;
        uniform int uFlame;
        uniform int uFirePass;
        uniform int uSpecies;
        out vec4 FragColor;
        float hash21(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
        float noise21(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),mix(hash21(i+vec2(0,1)),hash21(i+vec2(1,1)),f.x),f.y); }
        void main(){
          vec3 n=normalize(vNormal);
          vec3 l=normalize(uSunDirection);
          float direct=max(dot(n,l),0.0);
          vec3 shadowCoord=vLightPosition.xyz/vLightPosition.w*0.5+0.5;
          float bias=max(0.00075*(1.0-dot(n,l)),0.00018);
          float shadow=0.0;
          if(shadowCoord.z<1.0 && all(greaterThanEqual(shadowCoord.xy,vec2(0.0))) && all(lessThanEqual(shadowCoord.xy,vec2(1.0)))){
            vec2 texel=1.0/vec2(textureSize(uShadowMap,0));
            for(int x=-1;x<=1;x++) for(int y=-1;y<=1;y++){
              float closest=texture(uShadowMap,shadowCoord.xy+vec2(x,y)*texel).r;
              shadow += shadowCoord.z-bias>closest ? 0.22 : 1.0;
            }
            shadow/=9.0;
          } else shadow=1.0;
          float hemi=0.62+0.31*max(n.y,0.0);
          float fleck=0.965+0.035*sin(vPosition.x*2.1+sin(vPosition.z*1.7))*sin(vPosition.z*1.3);
          vec3 texel=texture(uTexture,vUv).rgb;
          float fireMask=step(0.12,texel.r-texel.g)*step(0.10,texel.r-texel.b)*step(0.20,texel.r)*smoothstep(1.12,1.32,vLocalY);
          if(uFlame==1 && fireMask>0.5 && uFirePass==0) discard;
          if(uFlame==1 && fireMask<=0.5 && uFirePass==1) discard;
          vec3 albedo=uUseTexture==1 ? texel : vColor;
          if(uUseTexture==0){
            vec2 surface=abs(n.y)>0.70 ? vPosition.xz : (abs(n.x)>abs(n.z) ? vPosition.zy : vPosition.xy);
            float broad=noise21(surface*2.7);
            float fine=noise21(surface*17.0);
            float flecks=hash21(floor(surface*41.0));
            if(vColor.g>vColor.r*1.10 && vColor.g>vColor.b*1.22)
              albedo*=0.78+0.30*broad+0.12*fine;
            else if(vColor.r>vColor.g*1.18 && vColor.g>vColor.b*1.16)
              albedo*=0.82+0.26*broad+0.10*fine;
            else
              albedo*=0.86+0.18*broad+0.08*fine+0.06*flecks;
          }
          vec3 color=albedo*hemi*(0.78+0.40*direct*shadow)*fleck;
          vec3 viewDir=normalize(uCamera-vPosition);
          float glow=pow(max(dot(reflect(-l,n),viewDir),0.0),22.0);
          color += vec3(0.22,0.13,0.075)*glow;
          if(uFlame==1 && fireMask>0.5){
            float flicker=0.88+0.12*sin(uTime*14.0+vPosition.y*23.0+vPosition.x*9.0);
            vec3 fireColor=mix(vec3(1.0,0.20,0.025),vec3(1.0,0.72,0.20),clamp(texel.g*0.95,0.0,0.72));
            color=mix(color,fireColor,0.36)*flicker;
            color+=fireColor*0.30*flicker;
          }
          if(uSpecies==3){
            float rim=pow(1.0-max(dot(normalize(vNormal),viewDir),0.0),2.0);
            color+=vec3(0.28,0.68,1.0)*rim*0.48;
          }
          if(uUseTexture==0 && albedo.b>albedo.r*1.45 && albedo.b>albedo.g*1.16)
            color+=vec3(0.20,0.045,0.56)*(0.72+0.28*sin(uTime*2.4+vPosition.y*2.0));
          float distanceToEye=length(uCamera-vPosition);
          float fog=1.0-exp(-distanceToEye*distanceToEye*0.00005);
          vec3 horizon=mix(vec3(0.89,0.69,0.56),vec3(0.55,0.61,0.70),clamp(vPosition.y*0.055,0.0,1.0));
          color=mix(color,horizon,clamp(fog,0.0,0.82));
          color=color/(color+vec3(0.72));
          float alpha=uAlpha;
          if(uFlame==1 && fireMask>0.5) alpha*=1.0-smoothstep(1.66,1.82,vLocalY);
          FragColor=vec4(pow(max(color,vec3(0.0)),vec3(1.0/2.2)),alpha);
        }
        """;

    private const string ShadowVertex = """
        #version 330 core
        layout(location=0) in vec3 aPosition;
        uniform mat4 uModel;
        uniform mat4 uLightView;
        uniform mat4 uLightProjection;
        void main(){ gl_Position=uLightProjection*uLightView*uModel*vec4(aPosition,1.0); }
        """;

    private const string ShadowFragment = """
        #version 330 core
        void main(){}
        """;

    private const string SkyVertex = """
        #version 330 core
        out vec2 vUv;
        void main(){ vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); vUv=p; gl_Position=vec4(p*2.0-1.0,1.0,1.0); }
        """;

    private const string SkyFragment = """
        #version 330 core
        in vec2 vUv;
        uniform float uTime;
        out vec4 FragColor;
        float hash21(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
        float noise2(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),mix(hash21(i+vec2(0,1)),hash21(i+vec2(1,1)),f.x),f.y); }
        float clouds(vec2 p){ float v=0.0,a=0.56; for(int i=0;i<4;i++){ v+=noise2(p)*a; p=p*2.03+vec2(17.3,9.1); a*=0.5; } return v; }
        void main(){
          vec3 zenith=vec3(0.43,0.57,0.78), mid=vec3(0.91,0.67,0.57), horizon=vec3(1.0,0.78,0.59);
          float h=clamp(vUv.y,0.0,1.0);
          vec3 sky=mix(horizon,mid,smoothstep(0.05,0.70,h));
          sky=mix(sky,zenith,smoothstep(0.46,1.0,h));
          float sun=exp(-dot(vUv-vec2(0.76,0.72),vUv-vec2(0.76,0.72))*145.0);
          sky=mix(sky,vec3(1.0,0.83,0.63),sun*0.68);
          float cloud=clouds(vec2(vUv.x*6.0+uTime*0.002,vUv.y*5.0));
          float bank=smoothstep(0.49,0.69,cloud)*smoothstep(0.22,0.39,vUv.y)*(1.0-smoothstep(0.78,0.95,vUv.y));
          sky=mix(sky,vec3(1.0,0.81,0.70),bank*0.46);
          FragColor=vec4(sky,1.0);
        }
        """;

    private void Close()
    {
        foreach (var character in characters) character.Dispose();
        if (gl is { } api)
        {
            api.DeleteBuffer(vbo); api.DeleteVertexArray(vao); api.DeleteVertexArray(skyVao);
            api.DeleteFramebuffer(shadowFbo); api.DeleteTexture(shadowDepth); api.DeleteProgram(shadowProgram);
            api.DeleteProgram(program); api.DeleteProgram(skyProgram);
        }
        input?.Dispose();
        gl?.Dispose();
    }

    public void Dispose() => window.Dispose();
}
