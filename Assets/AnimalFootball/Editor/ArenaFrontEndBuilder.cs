using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AnimalFootball.Editor
{
    public static class ArenaFrontEndBuilder
    {
        static readonly Color Ink = new Color(.15f, .12f, .18f), Cream = new Color(1, .98f, .9f), Yellow = new Color(1, .79f, .12f), Mint = new Color(.2f, .85f, .65f);
        static Font font;
        static Sprite rounded;
        static ArenaFrontEnd front;
        static ArenaUI ui;
        public static void BuildAndPreview()
        {
            ArenaSceneBuilder.BuildAll();
            ArenaValidation.RenderPreviews();
        }
        public static void Build(ArenaController arena)
        {
            ui = arena.ui;
            font = ui.animalName.font; rounded = RoundSprite();
            front = arena.gameObject.AddComponent<ArenaFrontEnd>(); front.arena = arena;
            var root = ui.transform;
            var opening = Screen("01 Opening and title", root, new Color(.08f, .48f, .42f)); front.opening = opening.gameObject;
            var account = Screen("02 Login and registration", root, new Color(.84f, .95f, .9f)); front.account = account.gameObject;
            var lobby = Screen("03 Character lobby", root, new Color(.12f, .57f, .48f)); front.home = lobby.gameObject;
            var shop = Screen("04 Animal shop", root, new Color(.12f, .35f, .68f)); front.store = shop.gameObject;
            // Existing dialogs stay above the front-end pages.
            opening.SetSiblingIndex(1); account.SetSiblingIndex(2); lobby.SetSiblingIndex(3); shop.SetSiblingIndex(4);
            BuildOpening(opening); BuildAccount(account); BuildLobby(lobby); BuildShop(shop);
            arena.gameObject.AddComponent<UISound>();
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button != front.continueButton)
                {
                    button.gameObject.AddComponent<UIJuice>();
                    var image = button.GetComponent<Image>(); image.sprite = rounded; image.type = Image.Type.Sliced;
                }
            foreach (var panel in new[] { ui.resultPanel, ui.onlinePanel, ui.shopPanel, ui.helpPanel })
            { var image = panel.GetComponent<Image>(); image.sprite = rounded; image.type = Image.Type.Sliced; }
            foreach (var action in root.GetComponentsInChildren<ArenaActionButton>(true)) action.gameObject.AddComponent<UIJuice>();
            foreach (var page in new[] { account, lobby, shop, (RectTransform)ui.resultPanel.transform, (RectTransform)ui.shopPanel.transform })
            { page.gameObject.AddComponent<CanvasGroup>(); page.gameObject.AddComponent<UIPageEntrance>(); }
            opening.gameObject.SetActive(true); account.gameObject.SetActive(false); lobby.gameObject.SetActive(false); shop.gameObject.SetActive(false);
            ui.lobby.SetActive(false); ui.coins.gameObject.SetActive(false); ui.help.gameObject.SetActive(false);
            ui.onlineStatus.text = "아이디와 비밀번호로 시작하세요.";
            ui.accountClose.GetComponentInChildren<Text>().text = "닫기";
            var title = ui.onlinePanel.transform.Find("Title"); if (title != null) title.GetComponent<Text>().text = "친구와 한 판!";
        }
        static void BuildOpening(RectTransform root)
        {
            Decorate(root, new Color(.2f, .72f, .53f));
            T(root, "Tag", "작은 발로, 큰 한 방!", 26, new Vector2(0, 310), new Vector2(700, 45), Cream);
            front.openingAnimals = new RectTransform[4];
            Vector2[] positions = { new Vector2(-450, 95), new Vector2(450, 100), new Vector2(-480, -220), new Vector2(470, -220) };
            for (int i = 0; i < 4; i++)
            {
                front.openingAnimals[i] = Pic(root, "Opening " + AnimalInfo.Ids[i], ui.portraits[i], positions[i], new Vector2(310, 310)).rectTransform;
            }
            var ball = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AnimalFootball/Art/ball.png");
            front.openingBall = Pic(root, "Flying football", ball, new Vector2(0, 120), new Vector2(135, 135)).rectTransform;
            var logo = Box(root, "Title impact", new Vector2(0, -95), new Vector2(700, 210), Yellow); front.logo = logo;
            T(logo, "Logo", "와일드 킥", 89, new Vector2(0, 24), new Vector2(650, 125), Ink);
            logo.localRotation = Quaternion.Euler(0, 0, -3);
            Pic(logo, "Logo football", Art("ball"), new Vector2(-290, 50), new Vector2(70, 70));
            T(logo, "Subline", "동물들의 왁자지껄 축구 대전", 25, new Vector2(0, -65), new Vector2(640, 45), Ink);
            front.prompt = T(root, "Press any key", "아무 키나 누르세요 · 화면을 터치하세요", 25, new Vector2(0, -310), new Vector2(900, 55), Cream);
            // Transparent full-screen button accepts mobile taps as well as mouse clicks.
            var tap = Box(root, "Tap to connect", Vector2.zero, new Vector2(1400, 760), Color.clear, false);
            tap.anchorMin = Vector2.zero; tap.anchorMax = Vector2.one; tap.sizeDelta = Vector2.zero;
            front.continueButton = tap.gameObject.AddComponent<Button>();
            front.skip = B(root, "Skip opening", "건너뛰기  ›", new Vector2(580, 325), new Vector2(170, 45), Cream);
        }
        static void BuildAccount(RectTransform root)
        {
            T(root, "Brand", "와일드 킥", 48, new Vector2(-410, 290), new Vector2(450, 80), Ink);
            Pic(root, "Welcome goat", ui.portraits[0], new Vector2(-410, 20), new Vector2(380, 380));
            T(root, "Welcome", "우리 팀에 합류할 준비 됐나요?", 25, new Vector2(-400, -220), new Vector2(520, 65), Ink);
            var form = Box(root, "Account card", new Vector2(265, 0), new Vector2(590, 570), Cream);
            T(form, "Heading", "반가워요, 선수님!", 37, new Vector2(0, 210), new Vector2(530, 65), Ink);
            T(form, "Hint", "로그인하거나 새 계정을 만들어 시작하세요", 20, new Vector2(0, 150), new Vector2(530, 40), Ink);
            Move(ui.username.transform, form, new Vector2(0, 65), new Vector2(480, 62));
            Move(ui.password.transform, form, new Vector2(0, -20), new Vector2(480, 62));
            Move(ui.login.transform, form, new Vector2(0, -110), new Vector2(480, 62)); Style(ui.login, Yellow);
            Move(ui.register.transform, form, new Vector2(0, -185), new Vector2(480, 52)); Style(ui.register, Mint);
            front.authNotice = T(form, "Account feedback", "", 17, new Vector2(0, -245), new Vector2(530, 48), Ink);
            var back = B(root, "Return title", "‹  타이틀", new Vector2(-570, -315), new Vector2(180, 50), Cream); Click(back, front, "ShowTitle");
        }
        static void BuildLobby(RectTransform root)
        {
            Decorate(root, new Color(.2f, .67f, .51f));
            var profile = Box(root, "Player profile", new Vector2(-390, 320), new Vector2(520, 65), Cream);
            front.identity = T(profile, "Player name", "나의 라커룸", 24, Vector2.zero, new Vector2(480, 50), Ink);
            var money = Box(root, "Coin balance", new Vector2(440, 320), new Vector2(250, 65), Yellow);
            front.balance = T(money, "Coins", "0 C", 29, Vector2.zero, new Vector2(225, 50), Ink);
            var exit = B(root, "Settings", "설정", new Vector2(625, 320), new Vector2(125, 50), Cream); Click(exit, front, "OpenSettings");
            front.settings = Box(root, "Settings panel", Vector2.zero, new Vector2(500, 350), Cream).gameObject;
            T(front.settings.transform, "Title", "설정", 36, new Vector2(0, 120), new Vector2(450, 65), Ink);
            var signout = B(front.settings.transform, "Sign out", "로그아웃", new Vector2(0, 15), new Vector2(390, 65), Yellow); Click(signout, front, "SignOut");
            var closeSettings = B(front.settings.transform, "Close settings", "돌아가기", new Vector2(0, -80), new Vector2(390, 65), Mint); Click(closeSettings, front, "CloseSettings");
            front.settings.SetActive(false);
            var platform = Pic(root, "Character platform", Art("circle"), new Vector2(-365, -110), new Vector2(440, 100)); platform.preserveAspect = false; platform.color = new Color(.05f, .32f, .28f);
            var rim = Pic(root, "Platform rim", Art("ring"), new Vector2(-365, -100), new Vector2(430, 95)); rim.preserveAspect = false; rim.color = Mint;
            front.hero = Pic(root, "Selected character", ui.portraits[0], new Vector2(-365, 70), new Vector2(370, 370));
            front.heroName = T(root, "Character name", "염소", 40, new Vector2(-365, -165), new Vector2(500, 60), Cream);
            front.heroSkill = T(root, "Character abilities", "들이받기 / 사탄화", 22, new Vector2(-365, -215), new Vector2(590, 45), Cream);
            front.selection = new Image[AnimalInfo.Ids.Length];
            for (int i = 0; i < AnimalInfo.Ids.Length; i++)
            {
                var card = B(root, "Select " + AnimalInfo.Ids[i], "", new Vector2(-550 + i * 122, -300), new Vector2(108, 100), Cream);
                front.selection[i] = card.GetComponent<Image>(); Pic(card.transform, "Portrait", ui.portraits[i], Vector2.zero, new Vector2(93, 93));
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(card.onClick, front.Select, i);
            }
            Mode(root, ui.online, "친구와 대전", "방을 만들고 함께 킥오프!", new Vector2(410, 105), new Vector2(480, 270), Yellow, "01");
            Mode(root, ui.practice, "연습 경기", "AI와 가볍게 한 판", new Vector2(285, -130), new Vector2(230, 170), new Color(.55f, .83f, 1), "02");
            Mode(root, ui.localVersus, "함께 플레이", "한 PC에서 2인 대전", new Vector2(535, -130), new Vector2(230, 170), new Color(.83f, .7f, 1), "03");
            var shop = B(root, "Open animal shop", "동물 상점", new Vector2(285, -290), new Vector2(230, 80), Cream); Click(shop, front, "OpenShop");
            Move(ui.motionLab.transform, root, new Vector2(535, -290), new Vector2(230, 80)); Style(ui.motionLab, Cream); ui.motionLab.GetComponentInChildren<Text>().text = "모션 연습";
            // Account identity is separate from the mode-card caption.
            ui.accountLabel = T(root, "Legacy account binding", "", 1, new Vector2(0, 1000), new Vector2(1, 1), Color.clear);
            front.settings.transform.SetAsLastSibling();
        }
        static void BuildShop(RectTransform screen)
        {
            var backdrop=Pic(screen,"Club stadium",Resources.Load<Sprite>("Lobby/stadium"),Vector2.zero,Vector2.zero);backdrop.preserveAspect=false;backdrop.rectTransform.anchorMin=Vector2.zero;backdrop.rectTransform.anchorMax=Vector2.one;backdrop.rectTransform.sizeDelta=Vector2.zero;
            var shade=Box(screen,"Stadium tint",Vector2.zero,Vector2.zero,new Color(.025f,.21f,.19f,.72f),false);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.sizeDelta=Vector2.zero;shade.GetComponent<Image>().raycastTarget=false;
            var root=Box(screen,"Shop safe layout",Vector2.zero,new Vector2(1400,760),Color.clear,false);root.GetComponent<Image>().raycastTarget=false;
            var presentation=screen.gameObject.AddComponent<ShopPresentation>();presentation.front=front;presentation.layout=root;
            var back=B(root,"Shop back","<  로비",new Vector2(-590,320),new Vector2(150,64),Cream);Click(back,front,"OpenLobby");
            T(root,"Shop title","동물 상점",40,new Vector2(-340,323),new Vector2(300,65),Cream);
            T(root,"Shop subtitle","우리 구단의 다음 스타를 만나세요",22,new Vector2(-5,320),new Vector2(380,55),Cream);
            var wallet=Box(root,"Shop wallet",new Vector2(370,320),new Vector2(230,64),Yellow);
            front.shopBalance=T(wallet,"Shop coins","0 C",28,Vector2.zero,new Vector2(215,55),Ink);
            var ticket=Box(root,"Ticket wallet",new Vector2(590,320),new Vector2(190,64),Cream);presentation.tickets=T(ticket,"Tickets","뽑기권 0",25,Vector2.zero,new Vector2(180,55),Ink);
            var book=Box(root,"Player collection",new Vector2(-350,-25),new Vector2(630,555),Cream);
            presentation.collection=T(book,"Collection count","동물 도감",26,new Vector2(-135,235),new Vector2(330,44),Ink);
            var meter=Box(book,"Collection track",new Vector2(175,235),new Vector2(220,14),new Color(.78f,.86f,.79f));
            var fill=Pic(meter,"Collection progress",Art("circle"),Vector2.zero,new Vector2(220,14));fill.preserveAspect=false;fill.color=Mint;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;presentation.progress=fill;
            front.shopStates=new Text[AnimalInfo.Ids.Length];presentation.cards=new Image[AnimalInfo.Ids.Length];presentation.badges=new Image[AnimalInfo.Ids.Length];
            for(int i=0;i<AnimalInfo.Ids.Length;i++){
                var card=B(book,"Shop "+AnimalInfo.Ids[i],"",new Vector2(-240+i%5*120,140-i/5*158),new Vector2(112,148),Cream);presentation.cards[i]=card.GetComponent<Image>();
                var pad=Pic(card.transform,"Portrait pad",Art("circle"),new Vector2(0,22),new Vector2(96,96));pad.color=new Color(.14f,.65f,.53f,.16f);
                Pic(card.transform,"Animal",ui.portraits[i],new Vector2(0,25),new Vector2(100,96));
                T(card.transform,"Name",AnimalInfo.Names[i],24,new Vector2(0,-27),new Vector2(108,30),Ink);
                var badge=Box(card.transform,"Ownership",new Vector2(0,-57),new Vector2(100,26),Mint);presentation.badges[i]=badge.GetComponent<Image>();
                front.shopStates[i]=T(badge,"State","미보유",20,Vector2.zero,new Vector2(98,26),Color.white);
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(card.onClick,front.SelectStore,i);
            }
            var detail=Box(root,"Selected animal offer",new Vector2(345,35),new Vector2(640,445),Cream);
            var stage=Box(detail,"Player display",new Vector2(-170,40),new Vector2(280,280),new Color(.08f,.46f,.42f));
            var ring=Pic(stage,"Spotlight",Art("circle"),new Vector2(0,8),new Vector2(240,240));ring.color=new Color(.6f,.95f,.7f,.22f);
            var ground=Pic(stage,"Player shadow",Art("circle"),new Vector2(0,-108),new Vector2(180,25));ground.preserveAspect=false;ground.color=new Color(.02f,.21f,.16f,.4f);
            T(stage,"Player label","WILD KICK CLUB",16,new Vector2(0,125),new Vector2(250,28),Cream);
            front.shopHero=Pic(detail,"Offer portrait",ui.portraits[0],new Vector2(-170,35),new Vector2(245,245));
            front.shopName=T(detail,"Offer title","염소",42,new Vector2(145,160),new Vector2(310,60),Ink);
            front.shopDescription=T(detail,"Offer abilities","",24,new Vector2(145,25),new Vector2(310,205),Ink);
            front.purchase=B(detail,"Unlock animal","",new Vector2(0,-145),new Vector2(580,65),Mint);front.shopPrice=front.purchase.GetComponentInChildren<Text>();front.shopPrice.fontSize=28;
            front.shopNotice=T(detail,"Purchase feedback","",18,new Vector2(0,-199),new Vector2(600,38),Ink);
            var recruit=B(root,"Draw recruit button","",new Vector2(345,-270),new Vector2(640,120),Yellow);presentation.draw=recruit;
            T(recruit.transform,"Draw title","동물 뽑기",37,new Vector2(50,24),new Vector2(440,55),Ink);
            presentation.drawHint=T(recruit.transform,"Draw cost","300 C · 새 동물 확정",23,new Vector2(50,-25),new Vector2(440,40),Ink);
            var capsule=Pic(recruit.transform,"Recruit capsule",Art("circle"),new Vector2(-230,0),new Vector2(94,94));capsule.color=new Color(.03f,.52f,.45f);presentation.capsule=capsule.rectTransform;
            var inner=Pic(capsule.transform,"Cream shell",Art("circle"),Vector2.zero,new Vector2(78,78));inner.color=Cream;T(capsule.transform,"Capsule star","★",45,Vector2.zero,new Vector2(75,75),new Color(.04f,.45f,.4f));
            T(recruit.transform,"Draw arrow",">",35,new Vector2(285,0),new Vector2(40,65),Ink);
            Move(ui.shop.transform,root,new Vector2(-350,-340),new Vector2(600,54));Style(ui.shop,Cream);ui.shop.GetComponentInChildren<Text>().text="코인 충전 체험 · 광고 / 모의 결제";ui.shop.GetComponentInChildren<Text>().fontSize=22;
        }
        static void Mode(Transform parent, Button b, string title, string subtitle, Vector2 pos, Vector2 size, Color color, string number)
        {
            Move(b.transform, parent, pos, size); Style(b, color); b.GetComponentInChildren<Text>().text = "";
            if (number == "01")
            {
                Pic(b.transform, "Left rival", ui.portraits[0], new Vector2(-115, 55), new Vector2(140, 140));
                Pic(b.transform, "Right rival", ui.portraits[1], new Vector2(115, 55), new Vector2(140, 140));
                Pic(b.transform, "Match ball", Art("ball"), new Vector2(0, 52), new Vector2(85, 85));
            }
            else Pic(b.transform, "Mode illustration", number == "02" ? Art("ball") : ui.portraits[2], new Vector2(0, 42), new Vector2(78, 78));
            T(b.transform, "Mode title", title, size.x > 300 ? 44 : 28, new Vector2(0, -size.y * .12f), new Vector2(size.x - 20, 60), Ink);
            T(b.transform, "Mode subtitle", subtitle, 17, new Vector2(0, -size.y * .34f), new Vector2(size.x - 20, 36), Ink);
        }
        static void Click(Button b, ArenaFrontEnd target, string method)
        {
            UnityAction callback = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, callback);
        }
        static RectTransform Screen(string name, Transform parent, Color color)
        {
            var r = Box(parent, name, Vector2.zero, new Vector2(1400, 760), color, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; return r;
        }
        static void Decorate(Transform parent, Color color)
        {
            for (int i = 0; i < 9; i++)
            {
                color.a = .3f;
                var d = Box(parent, "Background stripe " + i, new Vector2(-1000 + i * 270, 0), new Vector2(115, 1600), color, false);
                d.localRotation = Quaternion.Euler(0, 0, -28); d.GetComponent<Image>().raycastTarget = false;
            }
        }
        static RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool round = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchoredPosition = pos; r.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = color;
            if (round) { image.sprite = rounded; image.type = Image.Type.Sliced; var shadow = go.AddComponent<Shadow>(); shadow.effectColor = new Color(.06f, .12f, .16f, .3f); shadow.effectDistance = new Vector2(0, -5); }
            return r;
        }
        static Text T(Transform parent, string name, string value, int size, Vector2 pos, Vector2 bounds, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); var r = (RectTransform)go.transform;
            r.SetParent(parent, false); r.anchoredPosition = pos; r.sizeDelta = bounds;
            var t = go.GetComponent<Text>(); t.font = font; t.text = value; t.fontSize = size; t.fontStyle = size >= 28 ? FontStyle.Bold : FontStyle.Normal; t.alignment = TextAnchor.MiddleCenter; t.color = color; t.raycastTarget = false; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        static Image Pic(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var r = Box(parent, name, pos, size, Color.white, false); var image = r.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        static Sprite Art(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AnimalFootball/Art/" + name + ".png"); }
        static Button B(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color color)
        {
            var r = Box(parent, name, pos, size, color); var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = r.GetComponent<Image>();
            T(r, "Caption", text, 24, Vector2.zero, size - new Vector2(20, 8), Ink); return b;
        }
        static void Move(Transform transform, Transform parent, Vector2 pos, Vector2 size)
        {
            transform.SetParent(parent, false); var r = (RectTransform)transform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size;
            // Stretch existing text/input contents to their new control width.
            foreach (RectTransform child in r) { child.sizeDelta = size - new Vector2(24, 8); child.anchoredPosition = Vector2.zero; }
        }
        static void Style(Button button, Color color) { var image = button.GetComponent<Image>(); image.sprite = rounded; image.type = Image.Type.Sliced; image.color = color; button.GetComponentInChildren<Text>().color = Ink; }
        static Sprite RoundSprite()
        {
            const string path = "Assets/AnimalFootball/Art/ui-card.png";
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - 31.5f) - 18, 0), dy = Mathf.Max(Mathf.Abs(y - 31.5f) - 18, 0);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                texture.SetPixel(x, y, distance > 13 ? Color.clear : distance > 10 ? new Color(.16f, .15f, .19f) : Color.white);
            }
            texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 100; importer.spriteBorder = new Vector4(18, 18, 18, 18); importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}



