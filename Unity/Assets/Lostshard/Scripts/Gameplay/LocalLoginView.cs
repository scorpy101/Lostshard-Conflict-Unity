using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Security.Cryptography;
using Lostshard.UnityGame;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public sealed class LocalLoginView:MonoBehaviour
{
    [SerializeField]GameplaySession session;
    [SerializeField]InputField characterName;
    [SerializeField]Button connectButton;
    [SerializeField]Text status;
    [SerializeField]GameObject loginPanel,homePage,singlePage,multiPage,worldMotif;
    [SerializeField]PlayerCameraRig cameraRig;
    [SerializeField]PlayerMotor playerMotor;
    [SerializeField]string localProfileSlot="NetworkDev",worldStorageFolder="Worlds";
    [SerializeField]InputField worldName,serverAddress,serverPort;
    [SerializeField]Dropdown worldList;
    bool connecting;Process solo;
    [Serializable]public sealed class LocalWorld{public string id,name;public int seed=317;}
    LocalWorld[] worlds=Array.Empty<LocalWorld>();
    public bool Connecting=>connecting;
    public string WorldDirectory=>Path.Combine(Application.persistentDataPath,worldStorageFolder);
    public int WorldCount=>worlds.Length;
    public string LastError{get;private set;}
    void OnEnable(){if(session!=null)session.ConnectionFailed+=OnConnectionFailed;}
    void OnDisable(){if(session!=null)session.ConnectionFailed-=OnConnectionFailed;}
    void Start()
    {
        characterName.text=PlayerPrefs.GetString("lostshard.menu.name."+localProfileSlot,"Adventurer");
        if(serverAddress!=null)serverAddress.text=PlayerPrefs.GetString("lostshard.menu.host","127.0.0.1");
        if(serverPort!=null)serverPort.text=PlayerPrefs.GetString("lostshard.menu.port","26490");
        playerMotor.enabled=false;cameraRig.SetUiMode(true);cameraRig.enabled=false;ShowHome();
    }
    void Update(){if(session.Connected&&Keyboard.current!=null&&Keyboard.current.f10Key.wasPressedThisFrame)ReturnToTitle();}
    void Page(GameObject page){if(worldMotif!=null)worldMotif.SetActive(page==homePage);if(homePage!=null)homePage.SetActive(page==homePage);if(singlePage!=null)singlePage.SetActive(page==singlePage);if(multiPage!=null)multiPage.SetActive(page==multiPage);status.text="";}
    public void ShowHome()=>Page(homePage);
    public void ShowSingleplayer(){ReadWorlds();Page(singlePage);}
    public void ShowMultiplayer()=>Page(multiPage);
    public void ReadWorlds()
    {
        Directory.CreateDirectory(WorldDirectory);var list=new System.Collections.Generic.List<LocalWorld>();
        foreach(var file in Directory.GetFiles(WorldDirectory,"world-info.json",SearchOption.AllDirectories))
        {
            try{var w=JsonUtility.FromJson<LocalWorld>(File.ReadAllText(file));if(w!=null&&Guid.TryParse(w.id,out _))list.Add(w);}catch(IOException){}catch(ArgumentException){}
        }
        worlds=list.OrderBy(w=>w.name).ToArray();if(worldList==null)return;worldList.ClearOptions();worldList.AddOptions(worlds.Length==0?new System.Collections.Generic.List<string>{"No saved worlds yet"}:worlds.Select(w=>w.name).ToList());
        var selected=PlayerPrefs.GetString("lostshard.menu.world","");int index=Array.FindIndex(worlds,w=>w.id==selected);worldList.value=Math.Max(0,index);worldList.RefreshShownValue();
    }
    Guid Identity()
    {
        var key="lostshard.dev.identity."+localProfileSlot;
        if(!Guid.TryParse(PlayerPrefs.GetString(key),out var id)||id==Guid.Empty){id=Guid.NewGuid();PlayerPrefs.SetString(key,id.ToString());PlayerPrefs.Save();}return id;
    }
    public async void CreateWorldAndPlay()
    {
        if(connecting||!ValidName())return;var title=worldName.text.Trim();if(title.Length<1||title.Length>40){status.text="Give your world a name (1-40 characters).";return;}
        var w=new LocalWorld{id=Guid.NewGuid().ToString("N"),name=title};Directory.CreateDirectory(Path.Combine(WorldDirectory,w.id));File.WriteAllText(Path.Combine(WorldDirectory,w.id,"world-info.json"),JsonUtility.ToJson(w,true));ReadWorlds();worldList.value=Array.FindIndex(worlds,x=>x.id==w.id);await PlayWorld(w);
    }
    public async void PlaySelectedWorld(){if(connecting)return;if(worlds.Length==0){status.text="Create a world first.";return;}await PlayWorld(worlds[Mathf.Clamp(worldList.value,0,worlds.Length-1)]);}
    string ServerBinary()
    {
        var packaged=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Server","Lostshard.Server.dll"));if(File.Exists(packaged))return packaged;
#if UNITY_EDITOR
        var dev=Path.GetFullPath(Path.Combine(Application.dataPath,"../..","_codex_build/wildlife-feedback17/server/Lostshard.Server.dll"));if(File.Exists(dev))return dev;
#endif
        throw new FileNotFoundException("The local server is missing. Use the complete Lostshard build folder.");
    }
    async Task PlayWorld(LocalWorld world)
    {
        if(!ValidName())return;SetBusy(true);status.text="Opening "+world.name+"...";
        try
        {
            StopSolo();var id=Identity();var digest=SHA256.Create().ComputeHash(id.ToByteArray());var publicId=new Guid(digest.Take(16).ToArray());
            var save=Path.Combine(WorldDirectory,world.id,"world.json");var start=new ProcessStartInfo("dotnet"){Arguments="\""+ServerBinary()+"\" --solo-host "+publicId+" --save \""+save+"\" --world-seed "+world.seed,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
            solo=Process.Start(start);if(solo==null)throw new IOException("Could not start the local server.");
            var errors=solo.StandardError.ReadToEndAsync();var lineTask=solo.StandardOutput.ReadLineAsync();var finished=await Task.WhenAny(lineTask,Task.Delay(12000));if(finished!=lineTask)throw new IOException("Local server did not start in time.");
            var line=await lineTask;if(!int.TryParse(line,out var port)||port<1||port>65535)throw new IOException("Local server did not provide a port. "+(solo.HasExited?await errors:""));
            _=solo.StandardOutput.ReadToEndAsync();PlayerPrefs.SetString("lostshard.menu.world",world.id);await ConnectCore("127.0.0.1",port);
            if(!session.Connected)StopSolo();
        }
        catch(Exception e){Failure(e);StopSolo();}
        finally{SetBusy(false);}
    }
    bool ValidName(){var n=characterName.text.Trim();if(n.Length<3||n.Length>16||n.Any(c=>!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c==' '||c=='-'))){status.text="Name: 3-16 letters, numbers, spaces or hyphens.";return false;}return true;}
    public async void Connect()
    {
        if(connecting||!ValidName())return;var host=serverAddress!=null?serverAddress.text.Trim():"127.0.0.1";if(!int.TryParse(serverPort!=null?serverPort.text:"26490",out int port)||port<1||port>65535){status.text="Enter a port from 1 to 65535.";return;}
        SetBusy(true);status.text="Connecting...";
        try{PlayerPrefs.SetString("lostshard.menu.host",host);PlayerPrefs.SetString("lostshard.menu.port",port.ToString());await ConnectCore(host,port);}catch(Exception e){Failure(e);}finally{SetBusy(false);}
    }
    async Task ConnectCore(string host,int port)
    {
        var game=session.GetComponent<LostshardGameplay>();game.Configure(playerMotor.transform,host,port);var state=await session.ConnectAsync(Identity(),characterName.text.Trim(),0);if(this==null)return;
        if(!session.Connected){status.text=state.Notice==CombatNotice.NameRejected?"This name could not be registered on this server.":state.Notice.ToString();return;}
        characterName.text=game.RegisteredName;PlayerPrefs.SetString("lostshard.menu.name."+localProfileSlot,characterName.text);PlayerPrefs.Save();playerMotor.enabled=true;cameraRig.enabled=true;cameraRig.SetUiMode(false);loginPanel.SetActive(false);LastError=null;
    }
    void SetBusy(bool value){connecting=value;if(loginPanel!=null)foreach(var b in loginPanel.GetComponentsInChildren<Button>(true))b.interactable=!value;if(connectButton!=null)connectButton.interactable=!value;}
    void Failure(Exception e){LastError=e.Message;status.text=e.Message.Split((char)0)[0];}
    void OnConnectionFailed(Exception error){playerMotor.enabled=false;cameraRig.SetUiMode(true);cameraRig.enabled=false;loginPanel.SetActive(true);ShowHome();status.text="Connection lost. Choose a world or reconnect.";SetBusy(false);}
    void StopSolo(){if(solo==null)return;try{if(!solo.HasExited){solo.StandardInput.Close();if(!solo.WaitForExit(2500))solo.Kill();}}catch(InvalidOperationException){}finally{solo.Dispose();solo=null;}}
    public void ReturnToTitle(){StopSolo();SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
    public void Quit(){StopSolo();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void OnDestroy(){StopSolo();}
}
