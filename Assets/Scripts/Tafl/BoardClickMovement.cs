using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BoardClickMovement : MonoBehaviour
{
    // Scene references are assigned by the one-time editor setup.
    public Transform gameBoard;
    public Transform gamePieces;
    public Camera mainCamera;
    public Transform[] startingPieces;
    public Transform markerRoot;
    public GameObject parchmentBackdrop;
    public GameObject selectedMarkerPrefab;
    public GameObject legalMarkerPrefab;
    public GameObject traceMarkerPrefab;
    public int winsRequired = 2;
    public float moveDuration = 0.42f;
    public float computerDelay = 0.7f;

    const int N = TaflRules11.Size;
    const int White = TaflRules11.White, Black = TaflRules11.Black, King = TaflRules11.King;
    const float Top = 0.24f;
    const string Museum = "https://source.museum.ie/en-IE/Collections-Research/Irish-Antiquities-Division-Collections/Collections-List-%281%29/Viking/The-Ballinderry-gaming-board";
    readonly Color cream = new Color32(255,245,219,255);
    readonly Color ink = new Color32(38,31,25,255);
    readonly Color blue = new Color32(75,94,107,255);
    readonly Color gold = new Color32(208,160,72,255);
    readonly Vector2Int nowhere = new Vector2Int(-1,-1);
    int[,] board;
    Transform[,] models = new Transform[N,N];
    Transform markers;
    GameObject backdrop, modal, uiRoot;
    RectTransform ui;
    Text playerScoreText, computerScoreText, roundText, statusText, objectiveText;
    Font titleFont, bodyFont;
    Sprite blueButton, goldButton, bluePanel, goldPanel, sword;
    Vector2Int selected = new Vector2Int(-1,-1);
    int playerSide=White, turn=White, playerWins, computerWins, moveCount, roundNumber=1;
    bool busy, matchStarted, roundEnded;
    readonly Dictionary<string,int> repetitions = new Dictionary<string,int>();
    readonly System.Random random = new System.Random();
    readonly List<GameObject> highlights = new List<GameObject>();
    GameObject previousFrom, previousTo;

    void Start()
    {
        // The board and all 29 pieces are saved in the scene, not made in Play Mode.
        if(!gameBoard || !gamePieces || !mainCamera || !markerRoot ||
           startingPieces==null || startingPieces.Length!=29 ||
           !selectedMarkerPrefab || !legalMarkerPrefab || !traceMarkerPrefab)
        {
            Debug.LogError("Tafl: Required board or piece references are missing.");
            enabled=false; return;
        }
        foreach(Transform model in startingPieces)
            if(!model) { Debug.LogError("Tafl: a starting piece reference is missing."); enabled=false; return; }
        markers=markerRoot;
        backdrop=parchmentBackdrop;
        FitCamera();
        BuildUI();
        ResetGame();
    }

    Texture2D Texture(string name) { return Resources.Load<Texture2D>("TaflFinal/"+name); }

    void FitCamera()
    {
        float aspect=Mathf.Max(.3f,mainCamera.aspect);
        mainCamera.orthographicSize=Mathf.Max(8.4f,12.1f/aspect);
        if(backdrop)
            backdrop.transform.localScale=new Vector3(mainCamera.orthographicSize*2*aspect,mainCamera.orthographicSize*2,1);
    }

    GameObject PlaceMarker(GameObject prefab, string name, Vector3 position)
    {
        GameObject g=Instantiate(prefab,position,gameBoard.rotation,markers);
        g.name=name; return g;
    }

    Vector3 World(Vector2Int p)
    {
        return gameBoard.TransformPoint(new Vector3(p.x-5,Top,p.y-5));
    }

    void NewBoard()
    {
        ClearSelection(); ClearTrace();
        board=TaflRules11.StartingBoard();
        models=new Transform[N,N];
        int index=0;
        // Reuse the scene's original pieces each round, including captured ones.
        for(int x=0;x<N;x++) for(int z=0;z<N;z++)
            if(board[x,z]!=0)
            {
                Transform piece=startingPieces[index++];
                piece.position=World(new Vector2Int(x,z));
                piece.gameObject.SetActive(true);
                models[x,z]=piece;
            }
        turn=White; moveCount=0; roundEnded=false; busy=false;
        repetitions.Clear();
        repetitions[TaflRules11.PositionKey(board,turn)]=1;
        RefreshHUD();
    }

    public void ResetGame()
    {
        StopAllCoroutines(); matchStarted=false;
        playerWins=computerWins=0; roundNumber=1;
        NewBoard();
        ChooseSide();
    }

    void BeginMatch(int side)
    {
        playerSide=side; playerWins=computerWins=0; roundNumber=1; matchStarted=true;
        NewBoard();
        ShowRules(true);
    }

    void BeginTurn()
    {
        if(!matchStarted || roundEnded) return;
        List<TaflRules11.Move> legal=TaflRules11.Moves(board,turn);
        if(legal.Count==0) { EndRound(TaflRules11.Other(turn),"No legal moves remain."); return; }
        RefreshHUD();
        if(turn!=playerSide && !busy) StartCoroutine(ComputerTurn(legal));
    }

    void Update()
    {
        if(!mainCamera) return;
        FitCamera();
        if(!matchStarted || roundEnded || busy || modal || turn!=playerSide ||
           Mouse.current==null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if(EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;
        Ray ray=mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane=new Plane(gameBoard.up,gameBoard.TransformPoint(new Vector3(0,Top,0)));
        if(!plane.Raycast(ray,out float distance)) return;
        Vector3 point=gameBoard.InverseTransformPoint(ray.GetPoint(distance));
        Vector2Int cell=new Vector2Int(Mathf.RoundToInt(point.x+5),Mathf.RoundToInt(point.z+5));
        if(!TaflRules11.Inside(cell)) { ClearSelection(); return; }
        if(TaflRules11.Side(TaflRules11.At(board,cell))==playerSide)
        {
            if(selected==cell) ClearSelection(); else Select(cell);
            return;
        }
        if(TaflRules11.Inside(selected) && TaflRules11.Legal(board,selected,cell))
            StartCoroutine(PlayMove(new TaflRules11.Move(selected,cell)));
    }

    void Select(Vector2Int cell)
    {
        ClearSelection(); selected=cell;
        highlights.Add(PlaceMarker(selectedMarkerPrefab,"Selected square",World(cell)+gameBoard.up*.015f));
        foreach(var m in TaflRules11.Moves(board,playerSide))
            if(m.from==cell)
                highlights.Add(PlaceMarker(legalMarkerPrefab,"Legal destination",World(m.to)+gameBoard.up*.04f));
    }

    void ClearSelection()
    {
        selected=nowhere;
        foreach(var g in highlights) if(g) { g.SetActive(false); Destroy(g); }
        highlights.Clear();
    }

    void ClearTrace()
    {
        if(previousFrom) { previousFrom.SetActive(false); Destroy(previousFrom); }
        if(previousTo) { previousTo.SetActive(false); Destroy(previousTo); }
    }

    IEnumerator ComputerTurn(List<TaflRules11.Move> legal)
    {
        busy=true; RefreshHUD();
        yield return new WaitForSeconds(computerDelay);
        // If the rules panel was opened, wait until it's closed.
        while(modal) yield return null;
        var move=TaflRules11.ChooseMove(board,turn,legal,random);
        yield return PlayMove(move);
    }

    IEnumerator PlayMove(TaflRules11.Move move)
    {
        busy=true; ClearSelection(); ClearTrace(); RefreshHUD();
        previousFrom=PlaceMarker(traceMarkerPrefab,"Previous start",World(move.from)+gameBoard.up*.01f);
        previousTo=PlaceMarker(traceMarkerPrefab,"Previous end",World(move.to)+gameBoard.up*.01f);
        Transform model=models[move.from.x,move.from.y];
        Vector3 start=model.position,end=World(move.to);
        float duration=moveDuration + .035f*Vector3.Distance(start,end);
        for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
        {
            float t=Mathf.Clamp01(elapsed/duration);
            model.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t))+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.28f);
            yield return null;
        }
        model.position=end;
        models[move.from.x,move.from.y]=null; models[move.to.x,move.to.y]=model;
        int movedSide=turn;
        var captured=TaflRules11.Apply(board,move);
        foreach(Vector2Int p in captured)
        {
            Transform piece=models[p.x,p.y]; models[p.x,p.y]=null;
            if(piece) piece.gameObject.SetActive(false);
        }
        int winner=TaflRules11.Winner(board,movedSide);
        moveCount++;
        busy=false;
        if(winner!=0)
        {
            EndRound(winner,winner==Black?"The king reached an escape corner.":"The king was surrounded.");
            yield break;
        }
        turn=TaflRules11.Other(turn);
        string key=TaflRules11.PositionKey(board,turn);
        repetitions.TryGetValue(key,out int count); repetitions[key]=count+1;
        if(count+1>=3 || moveCount>=160)
        {
            EndRound(0,count+1>=3?"The same position occurred three times.":"The round reached the prototype move limit.");
            yield break;
        }
        BeginTurn();
    }

    void EndRound(int winner,string reason)
    {
        roundEnded=true; busy=false;
        if(winner==playerSide) playerWins++;
        else if(winner!=0) computerWins++;
        RefreshHUD();
        bool finished=playerWins>=Mathf.Max(1,winsRequired)||computerWins>=Mathf.Max(1,winsRequired);
        string heading=winner==0?"Comhscór / Draw":winner==playerSide?"Bua! / Round won":"Buaileadh thú / Round lost";
        if(finished) heading=playerWins>computerWins?"Bua! / Match won":"Buaileadh thú / Match lost";
        var card=OpenModal(900,490,heading);
        Label(card,"You  "+playerWins+"     |     "+computerWins+"  Computer",55,145,790,80,49,true,cream);
        Label(card,reason,85,232,730,70,27,false,cream);
        Button(card,finished?"Scéal an déantáin / Reveal artifact":winner==0?"Imir arís / Replay round":"An chéad bhabhta eile / Next round",
            145,350,610,76,()=>{if(finished) ShowArtifact(); else {if(winner!=0) roundNumber++; CloseModal(); NewBoard(); BeginTurn();}},true,26);
    }

    // UI is assembled automatically, with no Inspector wiring or scene edits.
    Sprite SpriteAsset(string name)
    {
        Texture2D texture=Texture(name);
        return texture?Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f)):null;
    }

    RectTransform RectAt(Transform parent,string name,float x,float y,float width,float height)
    {
        var g=new GameObject(name,typeof(RectTransform));
        RectTransform r=g.GetComponent<RectTransform>(); r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(width,height); return r;
    }

    Image Picture(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
    {
        RectTransform r=RectAt(parent,name,x,y,w,h);
        var i=r.gameObject.AddComponent<Image>(); i.sprite=sprite; i.raycastTarget=false;
        return i;
    }

    Text Label(Transform parent,string message,float x,float y,float w,float h,int size,bool heading,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
    {
        RectTransform r=RectAt(parent,"Text",x,y,w,h);
        Text t=r.gameObject.AddComponent<Text>();t.text=message;t.font=heading?titleFont:bodyFont;
        t.fontSize=size;t.color=color;t.alignment=anchor;t.raycastTarget=false;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
        return t;
    }

    void Button(Transform parent,string caption,float x,float y,float w,float h,UnityEngine.Events.UnityAction action,bool warm=false,int size=24)
    {
        Image i=Picture(parent,"Button",warm?goldButton:blueButton,x,y,w,h);
        i.raycastTarget=true;
        if(!i.sprite) i.color=warm?gold:blue;
        var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;b.onClick.AddListener(action);
        ColorBlock colors=b.colors;colors.highlightedColor=new Color(1.18f,1.18f,1.18f,1);colors.pressedColor=new Color(.8f,.8f,.8f,1);b.colors=colors;
        Label(i.transform,caption,9,0,w-18,h,size,true,warm?ink:cream);
    }

    RectTransform Panel(Transform parent,float x,float y,float w,float h,bool warm=false)
    {
        Image i=Picture(parent,"Panel",warm?goldPanel:bluePanel,x,y,w,h);
        i.raycastTarget=true;
        if(!i.sprite) i.color=warm?gold:blue;
        return i.rectTransform;
    }

    void BuildUI()
    {
        titleFont=Resources.Load<Font>("TaflFinal/TaflTitle");
        bodyFont=Resources.Load<Font>("TaflFinal/TaflBody");
        if(!titleFont) titleFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(!bodyFont) bodyFont=titleFont;
        blueButton=SpriteAsset("BlueButton"); goldButton=SpriteAsset("GoldButton");
        bluePanel=SpriteAsset("PanelBlue"); goldPanel=SpriteAsset("PanelGold"); sword=SpriteAsset("Sword");
        uiRoot=new GameObject("Tafl UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=uiRoot.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
        var scaler=uiRoot.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        // Center a 1600 x 900 layout at any screen resolution.
        ui=RectAt(uiRoot.transform,"Layout",0,0,1600,900);
        ui.anchorMin=ui.anchorMax=ui.pivot=new Vector2(.5f,.5f); ui.anchoredPosition=Vector2.zero;
        var es=EventSystem.current;
        if(!es)
        {
            var go=new GameObject("Tafl EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        var p=Panel(ui,38,30,292,125);
        playerScoreText=Label(p,"",12,8,268,109,32,true,cream);
        var c=Panel(ui,1270,30,292,125,true);
        computerScoreText=Label(c,"",12,8,268,109,32,true,ink);
        Picture(ui,"Sword",sword,420,24,76,76);
        Label(ui,"Ficheall  |  Tafl",490,15,620,62,53,true,ink);
        roundText=Label(ui,"",530,79,540,37,25,true,ink);
        statusText=Label(ui,"",36,280,278,115,31,true,ink);
        objectiveText=Label(ui,"",40,400,270,170,22,false,ink,TextAnchor.UpperCenter);
        Label(ui,"X  Escape corner\n●  Legal destination\nBlue = last move",1285,295,270,160,22,false,ink,TextAnchor.UpperLeft);
        Button(ui,"Rialacha / Rules",38,782,283,62,()=>ShowRules(false),false,26);
        Button(ui,"Ar ais / Main menu",1279,782,283,62,()=>SceneManager.LoadScene("MainMenu"),false,25);
        Button(ui,"Athimirt / New match",38,850,283,45,ResetGame,false,22);
        Button(ui,"Stair / History",1279,850,283,45,()=>{if(!busy && matchStarted) ShowArtifact();},false,22);
    }

    void RefreshHUD()
    {
        if(!playerScoreText) return;
        playerScoreText.text="Imreoir / Player\n"+playerWins;
        computerScoreText.text="Ríomhaire / Computer\n"+computerWins;
        roundText.text="Babhta / Round "+roundNumber+"   •   First to "+Mathf.Max(1,winsRequired);
        statusText.text=roundEnded?"Babhta críochnaithe\nRound complete":turn==playerSide?(busy?"Ag bogadh\nMoving":"Do sheal\nYour turn"):"Seal an ríomhaire\nComputer turn";
        objectiveText.text=playerSide==White?"White attackers\nCapture the gold king.":"Black defenders\nGuide the gold king to an X corner.";
    }

    RectTransform OpenModal(float w,float h,string heading)
    {
        CloseModal();
        RectTransform r=RectAt(ui,"Modal",0,0,1600,900);modal=r.gameObject;
        var shade=r.gameObject.AddComponent<Image>();shade.color=new Color(.10f,.08f,.06f,.72f);shade.raycastTarget=true;
        RectTransform card=Panel(r,(1600-w)/2,(900-h)/2,w,h);
        Picture(card,"Sword",sword,w-125,8,105,105);
        Label(card,heading,40,25,w-165,90,47,true,cream);
        return card;
    }

    void CloseModal()
    {
        if(modal) { modal.SetActive(false);Destroy(modal); modal=null; }
    }

    void ChooseSide()
    {
        var card=OpenModal(1050,560,"Roghnaigh taobh / Choose a side");
        Label(card,"Two sides. One king. Four escape corners.",50,125,950,65,30,true,cream);
        Label(card,"Na hionsaitheoirí\nWhite attackers\nSurround the king.",60,210,430,150,30,false,cream);
        Label(card,"Na cosantóirí\nBlack defenders\nEscort the king to a corner.",560,210,430,150,30,false,cream);
        Button(card,"Ionsaigh / Attack",75,390,410,80,()=>BeginMatch(White),true,30);
        Button(card,"Cosain / Defend",565,390,410,80,()=>BeginMatch(Black),false,30);
    }

    void ShowRules(bool starting)
    {
        if(!starting && (!matchStarted || roundEnded || busy)) return;
        var card=OpenModal(1390,780,"Rialacha an chluiche / Game rules");
        string objective=playerSide==White?"Na hionsaitheoirí: gabhaigí an rí. / White attackers: capture the king.":"Na cosantóirí: cosnaígí an rí. / Black defenders: escort the king to a corner.";
        Label(card,objective,55,112,1280,52,33,true,cream);
        Label(card,"Move any number of empty squares in a straight horizontal or vertical line. Never jump or move diagonally.",
            65,166,1260,70,26,false,cream);
        Diagram(card,90,255,"Gluaiseacht / Movement",0);
        Diagram(card,515,255,"Gabháil / Capture",1);
        Diagram(card,940,255,"An rí / The king",2);
        Label(card,"The king requires four attackers on the throne, three beside the empty throne, or two opposite supports elsewhere. Empty corners and the throne support captures. No piece may stop on an empty throne; only the king may enter corners.",
            70,570,1250,110,23,false,cream);
        Button(card,starting?"Imir / Play":"Lean ar aghaidh / Continue",445,685,500,70,()=>{CloseModal();if(starting) BeginTurn();},true,30);
    }

    void Diagram(Transform parent,float x,float y,string title,int type)
    {
        Label(parent,title,x,y,355,40,27,true,cream);
        int size=5;float step=43;float ox=x+70,oy=y+51;
        for(int row=0;row<size;row++) for(int col=0;col<size;col++)
        {
            var cell=Picture(parent,"Diagram tile",null,ox+col*step,oy+row*step,step-1,step-1);
            cell.color=(row+col)%2==0?new Color32(221,183,139,255):new Color32(180,132,88,255);
        }
        if(type==0)
        {
            DiagramToken(parent,ox,oy,2,2,"●",ink);
            for(int i=0;i<5;i++) if(i!=2)
            {
                DiagramToken(parent,ox,oy,i,2,i<2?"←":"→",new Color32(35,69,57,255));
                DiagramToken(parent,ox,oy,2,i,i<2?"↑":"↓",new Color32(35,69,57,255));
            }
        }
        else if(type==1)
        {
            DiagramToken(parent,ox,oy,1,2,"●",cream);
            DiagramToken(parent,ox,oy,2,2,"●",ink);
            DiagramToken(parent,ox,oy,3,2,"●",cream);
            DiagramToken(parent,ox,oy,3,3,"↑",ink);
        }
        else
        {
            DiagramToken(parent,ox,oy,2,2,"♛",gold);
            DiagramToken(parent,ox,oy,1,2,"●",cream);
            DiagramToken(parent,ox,oy,3,2,"●",cream);
            DiagramToken(parent,ox,oy,2,1,"●",cream);
            DiagramToken(parent,ox,oy,2,3,"●",cream);
        }
        Label(parent,type==0?"Only along open rows or columns.":type==1?"Trap an opposing piece on both sides.":"Four attackers trap the king here.",x,y+270,355,52,20,false,cream);
    }

    void DiagramToken(Transform parent,float x,float y,int col,int row,string text,Color color)
    { Label(parent,text,x+col*43,y+row*43,42,42,33,false,color); }

    void ShowArtifact()
    {
        bool finished=roundEnded;
        var card=OpenModal(1180,680,"Clár imeartha Bhaile an Doire / Ballinderry");
        Label(card,"Ireland • Viking Age • NMI 1932:6533",55,122,1070,60,33,true,cream);
        Label(card,"Fuarthas an clár seo i mBaile an Doire sa bhliain 1932. Tá 49 poll ann agus tá sé déanta as adhmad iúir.\n\nThe yew board was discovered in 1932 at Ballinderry crannog, County Westmeath. It has 49 peg holes, carved interlace, marked corners and center. The National Museum of Ireland associates it with Hnefatafl. Our 11 × 11 version is a modern interpretation inspired by the artifact, not a literal reconstruction.",
            85,205,1010,260,24,false,cream,TextAnchor.UpperLeft);
        Label(card,"An Ard-Mhúsaem / National Museum of Ireland",60,468,1060,45,25,true,cream);
        Button(card,"Féach ar an déantán / View artifact",260,525,660,65,()=>Application.OpenURL(Museum),true,28);
        Button(card,finished?"Athimirt / Play again":"Ar ais / Continue",65,605,480,58,()=>{if(finished) ResetGame();else CloseModal();},false,26);
        Button(card,"Príomh-roghchlár / Main menu",635,605,480,58,()=>SceneManager.LoadScene("MainMenu"),false,26);
    }
}
