using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class MatchmakingUI : MonoBehaviour
    {
        ArenaUI ui; ArenaController arena;
        Button automatic, friends, start; Text description;
        bool friendTab, active, assigned, wasOpen; int count; float began;
        AnimalKind animal;
        public bool LastMatchAutomatic { get; private set; }
        public bool IsSearching => active;
        public void QuickMatch()
        {
            if(active)return;
            ui.onlinePanel.SetActive(true);ui.UpdateAccount();Select(false);Toggle();
        }
        public void OpenFriends()
        {
            if(active)return;
            LastMatchAutomatic=false;ui.onlinePanel.SetActive(true);ui.UpdateAccount();Select(true);
        }
        public void Build(ArenaUI view, ArenaController controller)
        {
            ui=view;arena=controller;ui.selectedMode="duel";
            foreach(var control in new Component[]{ui.username,ui.password,ui.login,ui.register,ui.logout,ui.unlock,ui.shop})
                if(control.transform.IsChildOf(ui.onlinePanel.transform))control.gameObject.SetActive(false);
            var note=ui.onlinePanel.transform.Find("Data note");if(note!=null)note.gameObject.SetActive(false);
            foreach(var title in ui.onlinePanel.GetComponentsInChildren<Text>(true))if(title.text=="친구와 한 판!")title.text="온라인 대전";
            description=Instantiate(ui.onlineStatus,ui.onlinePanel.transform);description.name="Match rules";
            description.rectTransform.anchoredPosition=new Vector2(0,195);description.rectTransform.sizeDelta=new Vector2(640,85);description.fontSize=20;
            ui.onlineStatus.rectTransform.anchoredPosition=new Vector2(0,-185);ui.onlineStatus.rectTransform.sizeDelta=new Vector2(640,180);ui.onlineStatus.fontSize=20;
            automatic=Button("자동 매칭",new Vector2(-165,115),new Vector2(300,55),()=>Select(false));
            friends=Button("친구와 1대1",new Vector2(165,115),new Vector2(300,55),()=>Select(true));
            start=Button("매칭 시작",new Vector2(0,-25),new Vector2(620,85),Toggle);
            ui.accountClose.onClick.AddListener(Cancel);
            arena.network.Received+=Receive;arena.network.Failed+=Failure;
            Select(false);
        }
        Button Button(string text,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action)
        {
            var b=Instantiate(ui.createRoom,ui.onlinePanel.transform);b.name=text;b.gameObject.SetActive(true);b.onClick=new Button.ButtonClickedEvent();
            var r=b.GetComponent<RectTransform>();r.anchoredPosition=at;r.sizeDelta=size;
            b.GetComponentInChildren<Text>().text=text;b.GetComponentInChildren<Text>().fontSize=24;b.interactable=true;b.onClick.AddListener(action);return b;
        }
        void Select(bool friend)
        {
            if(active)return;friendTab=friend;if(friend)LastMatchAutomatic=false;
            automatic.GetComponent<Image>().color=!friend?new Color(1,.83f,.3f):new Color(.8f,.9f,.84f);
            friends.GetComponent<Image>().color=friend?new Color(1,.83f,.3f):new Color(.8f,.9f,.84f);
            description.text=friend?"친구와 즐기는 1대1 친선전\n방 코드를 만들어 친구에게 알려주세요":"4명이 모이면 자동으로 경기 시작!\n2대2 · 배틀로얄 중 무작위로 결정돼요";
            ui.room.gameObject.SetActive(friend);ui.joinRoom.gameObject.SetActive(friend);ui.createRoom.gameObject.SetActive(friend);start.gameObject.SetActive(!friend);
            ui.createRoom.GetComponentInChildren<Text>().text="친구와 1대1 방 만들기";
            ui.onlineStatus.text=friend?"친구의 코드를 입력하거나 방을 만들어주세요.":"선택한 동물로 참가합니다.\n현재는 실력 점수 제한 없이 매칭해요.";
        }
        void Toggle()
        {
            if(active){Cancel();return;}
            var profile=arena.network.Profile;
            if(profile==null){ui.Notify("먼저 로그인해주세요.");return;}
            animal=arena.selectedAnimal;
            if(profile.unlocked==null||Array.IndexOf(profile.unlocked,AnimalInfo.Ids[(int)animal])<0){ui.Notify("해금한 동물로 참가해주세요.");return;}
            active=true;assigned=false;count=0;began=Time.realtimeSinceStartup;
            arena.network.Matchmake(animal);
        }
        void Cancel()
        {
            if(!active)return;active=false;assigned=false;arena.network.Disconnect();ui.onlineStatus.text="매칭을 취소했어요.";
        }
        void Failure(string message){if(!active)return;active=false;assigned=false;ui.onlineStatus.text=message;}
        void Receive(NetworkEnvelope m)
        {
            if(!active)return;
            if(m.type=="match_waiting")count=m.count;
            if(m.type=="matched"){
                LastMatchAutomatic=true;
                assigned=true;arena.selectedAnimal=animal;ui.onlineStatus.text=FourPlayerPresentation.ModeName(m.mode)+" 매칭 완료!\n선수들의 연결을 기다리고 있어요.";
                arena.Connect(m.code);
            }
            if(m.type=="start"){active=false;assigned=false;}
        }
        void Update()
        {
            if(ui==null)return;
            if(ui.onlinePanel.activeSelf&&!wasOpen&&!active)Select(friendTab);wasOpen=ui.onlinePanel.activeSelf;
            automatic.interactable=friends.interactable=!active;
            start.interactable=arena.network.Profile!=null&&!assigned;
            start.GetComponentInChildren<Text>().text=assigned?"경기 연결 중…":active?"매칭 취소":"매칭 시작";
            if(active&&!assigned)ui.onlineStatus.text="상대를 찾는 중 · "+Mathf.FloorToInt(Time.realtimeSinceStartup-began)+"초\n참가자 "+count+" / 4명\n모이면 2대2 또는 배틀로얄로 시작해요.";
            if(active&&!ui.onlinePanel.activeSelf&&arena.Mode==ArenaMode.Lobby)Cancel();
        }
        void Start()
        {
            var front=arena.GetComponent<ArenaFrontEnd>();if(front==null)return;
            foreach(var text in front.home.GetComponentsInChildren<Text>(true)){
                if(text.text=="친구와 대전")text.text="빠른 매칭";
                if(text.text.Contains("방을 만들고 함께"))text.text="2대2 · 배틀로얄 랜덤";
            }
            var online=(RectTransform)ui.online.transform;online.anchoredPosition=new Vector2(410,135);online.sizeDelta=new Vector2(480,220);
            foreach(string name in new[]{"Left rival","Right rival","Match ball"}){
                var r=(RectTransform)online.Find(name);if(r==null)continue;r.sizeDelta*=.8f;r.anchoredPosition=new Vector2(r.anchoredPosition.x,45);
            }
            var friendButton=Button("친구와 1대1",new Vector2(410,-25),new Vector2(480,60),OpenFriends);
            friendButton.transform.SetParent(front.home.transform,false);friendButton.GetComponentInChildren<Text>().fontSize=30;
            foreach(var b in new[]{ui.practice,ui.localVersus}){
                var r=(RectTransform)b.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-165);r.sizeDelta=new Vector2(230,145);
            }
            front.settings.transform.SetAsLastSibling();
        }
        void OnDestroy(){if(arena!=null){arena.network.Received-=Receive;arena.network.Failed-=Failure;}}
    }
}
