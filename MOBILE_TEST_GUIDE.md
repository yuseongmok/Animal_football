# 공개 배포 접속

https://animal-football-arena.ragon--ower.workers.dev/unity/

PC가 꺼져 있어도 접속할 수 있으며 같은 Wi-Fi일 필요가 없습니다. 두 사람은 각각 회원가입 후 서로 다른 계정으로 로그인합니다. 한 사람이 방을 만들고 상대가 방 코드를 입력합니다. 로컬 서버 계정과 재화는 공개 서버로 이전되지 않았습니다.

2026-12-01 배포 확인: Unity 오프닝 실행, 두 계정 회원가입/로그인, WSS 방 참가·준비·경기 시작·상태 동기화. 실제 Android Chrome의 터치, 진동, 지연은 아래 체크리스트로 확인합니다.

공개 배포 갱신은 HTTPS Unity 빌드를 준비한 뒤 `node Tools/package_unity_web.mjs Builds/UnityPublic` 실행 후 web 폴더에서 `node node_modules/wrangler/bin/wrangler.js deploy`를 실행합니다. `npm run deploy`는 기존 JS 클라이언트 빌드 경로이므로 Unity 배포에 사용하지 않습니다. Brotli 파일은 Worker가 encodeBody: manual로 전달합니다.

---

# Android Chrome 테스트

PC와 휴대폰을 같은 공유기 네트워크에 연결하고 PC의 로컬 서버를 켜 둡니다. PC는 유선, 휴대폰은 Wi-Fi여도 같은 네트워크라면 가능합니다.

- 휴대폰: `http://192.168.45.47:8787/unity/`
- PC: `http://127.0.0.1:8787/unity/`
- 엔진 준비 시간 표시: 주소 뒤에 `?debug=1` 추가

가로로 회전한 뒤 기존 계정으로 로그인합니다. 처음이면 영문·숫자·밑줄 3~20자 아이디와 8자 이상의 비밀번호로 회원가입합니다. PC에서 만든 계정은 같은 서버에서 그대로 사용할 수 있습니다. 테스트 서버이며 PC가 꺼져 있으면 접속할 수 없습니다.

## 한 판 확인

1. 로딩 진행률이 끝나고 오프닝과 로그인 화면이 뜨는지 확인합니다.
2. 연습 경기에서 왼손 조이스틱을 유지하면서 오른손으로 박치기 버튼을 누르고 뗍니다. 동시 터치가 되어야 합니다.
3. 차징 완료의 금색 원, 제자리 박치기, 큰 공의 벽 반사를 확인합니다.
4. 모션 연습에서 궁극기를 사용하고 컷인·구르기·기절 회복을 확인합니다.
5. PC와 휴대폰에서 서로 다른 계정으로 같은 방에 들어가 한 경기를 완료합니다.
6. Chrome을 잠깐 다른 앱으로 전환했다가 돌아와 입력이 붙어 있지 않은지 확인합니다.
7. 득점 시 GOAL 팝업·캐릭터 세리머니·골대 흔들림이 다음 킥오프 전에 사라지는지 확인합니다.
8. 풀차징 완료음, 박치기·타격·궁극기 소리를 확인합니다. 경기 결과에서 연습/로컬의 `한 판 더!`는 점수와 시간을 초기화하고, 온라인의 재대전 버튼은 방 선택으로 이동해야 합니다.

기기 모델, 첫 접속과 재접속의 엔진 준비 시간, 끊김이 발생한 상황을 기록합니다. `엔진 준비`는 웹 로더가 초기화를 완료한 시점이며, 로그인과 실제 경기 접속 완료 시간은 별도입니다. PC 브라우저 결과를 휴대폰 성능으로 간주하지 않습니다.

페이지 자체가 열리지 않으면 같은 네트워크인지, PC 서버가 실행 중인지, Windows 방화벽에서 해당 Node 실행 파일의 로컬 접속이 허용되는지 확인합니다. 공유기의 게스트 Wi-Fi는 기기 간 통신을 차단할 수 있습니다.

## 빌드 갱신

같은 Wi-Fi의 HTTP 테스트는 Unity 메뉴 `Animal Football > Build Local WiFi Test Player`로 빌드한 뒤 프로젝트 루트에서:

```sh
node Tools/prepare_mobile_web.mjs
node web/server/local.mjs
```

서버가 이미 실행 중이면 중복 실행하지 않습니다. 코드가 변경되면 기존 서버를 종료한 뒤 다시 시작합니다. 공개 Cloudflare 배포 전에는 `Build Optimized Web Player`로 다시 빌드하고 준비 스크립트를 실행합니다. 이 빌드는 HTTPS 연결을 요구합니다. 배포용 파일 준비는 `node Tools/package_unity_web.mjs`이며, 이 문서의 로컬 테스트 주소는 공개 배포 주소가 아닙니다.

로컬 서버는 Brotli를 요청하지 않는 LAN HTTP 브라우저에 gzip 대체 파일을 제공합니다. 렌더 배율은 최대 1.5로 제한하며, 빌드 파일은 해시 이름과 캐시를 사용합니다.

## 2026-12-01 계정 상태 수정 검증

API의 일반 성공 응답이 Unity 계정 프로필을 비우던 문제를 수정했습니다. 브라우저에서 로그인 → 토끼 선택 → 기린 선택 → 방 생성 → 별도 WSS 상대 참가 → 온라인 경기 시작을 확인했습니다. 토끼 300 C, 기린 450 C 해금 조건은 유지합니다. 업데이트 후 페이지를 새로고침하고 로그인합니다.

## 2026-12-01 온라인 이동 반응 개선

일반 이동은 로컬 화면에서 즉시 예측하고 서버 위치에 부드럽게 보정합니다. 서버의 공·충돌·득점 데이터는 수정하지 않습니다. 기절, 넉백, 스킬 이동, 빙판에서는 서버 위치를 따르며 250ms 이상 스냅샷이 없으면 추가 예측을 중단합니다. 공은 화면 위치 보간을 적용합니다. 상대 캐릭터의 기존 보간은 유지합니다.

경기 상단 PING은 왕복 지연의 평활값이고, 수신은 최근 상태 메시지 도착 간격입니다. 서버가 15Hz로 전송하므로 수신 약 67ms는 정상이며 핑과 더하거나 동일하게 해석하지 않습니다. 500ms 이상 상태가 없으면 연결 지연을 표시합니다.

검증: OnlineMovementValidation.Run에서 즉시 이동, 즉시 정지, 서버 상태 불변, 통신 중단, 기절, 컷인, 벽 경계, 빙판 검증 통과. 공개 Unity에서 테스트 상대와 경기 시작, 좌우 이동·정지, 핑 표시 확인 및 콘솔 오류 없음. 브라우저 표시는 PING 41~42ms / 수신 67ms였고 별도 방 CLI 20회 측정은 중앙값 98ms / p95 105ms였습니다. 다른 방·환경 측정이므로 전후 개선 비교값이 아닙니다. 실제 휴대폰과 친구 환경에서 체감 확인이 필요합니다.

## 2026-12-01 전용 스킬 자세 스프라이트

펭귄 slide, 기린 spin 상태에서 각각 penguin-slide-pose.png와 giraffe-spin-pose.png를 표시합니다. 기존 Facing 리그와 별도의 루트 SpriteRenderer로 연결하여 기존 회전/압축 애니메이션이 새 그림에 적용되지 않습니다. 0.1초 전환, 서 있는 파츠 숨김, 스킬 종료 시 복귀, 기린 몸통 중심 회전을 적용했습니다.

GroundPoseValidation.Prepare: 두 캐릭터의 전용 Sprite 참조, 활성화, 기존 파츠 투명화, 종료 복귀 검증 통과. Validation/Dedicated-Ground-Poses.png에서 실제 Unity 렌더와 배율을 확인했습니다. 공개 빌드 약 10.52MiB (이전 10.34MiB). 생성 도구: built-in image_gen, 프롬프트: Tools/ground-pose-prompts.txt.

## 2026-12-01 진입·복귀 중간 자세

펭귄과 기린에 별도 crouch/rise 그림을 추가했습니다. 시작 0.22초 동안 서기→중간 자세→전용 스킬 자세로 전환합니다. 종료는 0.10초 제동/회전 감속, 0.12초 중간 자세 전환, 0.10초 서기 복귀입니다. 기절·새 스킬·득점·종료는 즉시 전환을 중단하고 서버 상태의 모션을 표시합니다. 컷인 freeze 동안 전환 시간과 회전을 진행하지 않습니다. 이동·충돌·스킬 지속시간에는 영향을 주지 않는 표시 전용 변경입니다.

GroundTransitionValidation.Prepare: 진입, freeze, 전용 자세, 복귀, 피격 중단, 재진입, 서기 복원, 가중치 합계 검증. Validation/Ground-Transition-Sequence.png는 위 펭귄/아래 기린, 왼쪽부터 진입·스킬·복귀 중·서기입니다. 복귀 중 스냅샷에서는 두 그림이 짧게 겹쳐 보이는 블렌딩을 확인할 수 있습니다. 내장 image_gen 사용; Tools/ground-transition-prompts.txt에 생성 프롬프트 저장.

## 2026-12-01 박치기 범위·타격 피드백 / 차징 이동

차징 중 앞쪽 24 단위 중심, 반경 48의 실제 공격 원을 표시합니다. 공의 중심이 아니라 공 가장자리가 원과 겹쳐도 맞습니다(공 반경 28). 방향선과 0.28초의 시각적 반동을 추가했습니다. 충돌 위치는 제자리 유지합니다.

서버/로컬 공통으로 타격 중심에서 대상 방향과 조준 방향의 내적이 0.85 이상이고 차징 70% 이상이면 clean(금색 큰 링, 묵직한 소리, 웹 진동 65ms), 정면의 낮은 차징은 light(흰색 작은 링, 짧은 소리, 10ms), 나머지는 glance(하늘색 링, 스치는 소리, 18ms)입니다. 피드백만 분류하며 기존 위력·판정 범위는 유지합니다. 온라인은 서버가 발행한 bump_hit 이벤트로만 재생하며 이벤트 ID로 중복 방지합니다. 진동은 공격자에게만 적용하며 브라우저 지원/사용자 설정에 따라 미작동할 수 있습니다.

차징 이동 감속을 제거했습니다. 일반 이동과 동일한 220→340 가속, 아날로그 입력, 얼음 이동을 유지합니다. 온라인 이동 예측도 charge 상태를 지원합니다. 기절 중 차징 유지 및 해제 예약 동작은 보존합니다.

검증: Node 전체 29개 통과. Unity BumpValidation: 좌우 정타/약타/빗맞음, 제자리 공격, 차징 이동속도 동일 검증. Validation/Bump-Range.png 실제 Unity 렌더 확인. Android Chrome 실기기에서 소리·진동 체감 강도 비교는 별도 확인 필요.

공개 배포 완료: 2b1b7168-c881-4b37-ab2b-b168540385b3. 빌드 10.74MiB(직전 10.72MiB). 공개 브라우저에서 로그인→모션 연습→Q 차징/해제→금색 정타 링과 공 발사 확인, 콘솔 오류 없음. 공개 서버의 별도 WSS 클라이언트 2개 ready/start/state 동기화 및 Brotli 로딩 검사 통과.

## 2026-12-01 4인 배틀로얄 / 2대2

온라인 대기실에서 1대1·2대2·4인 배틀로얄을 선택해 방을 생성합니다. 코드를 입력하는 참가자는 방에 저장된 모드를 자동으로 따릅니다. 두 신규 모드는 네 계정이 모두 입장하고 준비된 뒤 시작합니다. 로컬 연습/한 PC 2인 모드는 기존 1대1입니다.

- teams: 입장 좌석 0·2는 민트 팀, 1·3은 코랄 팀. 좌우 골대, 120초 팀 점수 경기. 아군 공격 밀치기는 비활성화하고 몸/공 충돌은 유지합니다.
- royale: 서·동·북·남의 네 골대를 각각 한 명이 수비. 마지막 공 접촉자의 개인 득점과 골대 주인의 실점을 기록합니다. 자책골/접촉 없는 골은 실점만 반영합니다. 120초 뒤 득점 내림차순→실점 오름차순→경기 시작 시 Fisher–Yates 추첨 순으로 1~4위를 확정합니다. 중도 이탈자는 최하위 그룹입니다.
- 12초 재접속 유예. 2대2는 동료 한 명 이탈 시 계속 진행하며 팀 전원이 이탈하면 패배. 배틀로얄은 이탈자를 제외하고 계속 진행하고 한 명만 남으면 종료. 준비 응답이 없으면 30초 뒤 방을 정리합니다.
- 서버 mode 저장, 빈 좌석 재사용, 4인 ready/start/state/result, 팀 승리 보상, 배틀로얄 순위 응답을 지원합니다.
- Unity 캐릭터/궁극기 조준/발자국/기절/박치기/동물별 효과 풀을 네 좌석으로 확장하고 펭귄 투사체 풀은 8개로 확장했습니다. 새 대형 이미지/영상은 추가하지 않았으며 공개 빌드 약 10.74MiB입니다.

검증: Node 전체 35개 통과. FourPlayerValidation에서 4번 좌석까지 캐릭터 및 모든 효과 풀 검사, 두 모드의 골대 렌더 검사. 공개 서버 four-player-smoke.mjs에서 두 모드 각각 인증된 WSS 클라이언트 4개의 경기 시작/동일 상태 수신 확인. 실제 휴대폰 네 대 동시 터치 플레이는 별도 확인 필요.

브라우저 검증: 공개 로그인→배틀로얄 방 생성→QA 3개 추가 접속→네 골대/네 캐릭터 표시→이동/박치기→120초 종료→1~4위 및 보상 표시 확인. 같은 브라우저로 2대2 방의 네 번째 좌석에 입장하여 팀 색상·이동·박치기 확인. 입장 welcome 직후 미리보기는 아직 2인 상태인 구간에서 로컬 표시 인덱스를 안전하게 처리하도록 수정했습니다. 배틀로얄 점수는 한 줄로 배치하고 안내를 우상단으로 옮겼으며, 경기 종료 후 연결 종료를 재접속 오류로 안내하지 않도록 처리했습니다.

최종 공개 배포: cc855b47-3519-4820-b593-6aa65ff51cd7. 압축 빌드 10.75MiB. 최종 브라우저에서 네 번째 좌석(남쪽) 입장 시 새 오류 없음, 네 방향 점수 모두 표시 확인. 844×390 가로 화면 확인 후 뷰포트 원복. 4인 경기에서 로비로 돌아온 뒤 기존 1대1 연습/점수판도 정상 확인. QA 계정 로그아웃 완료.

## 2026-12-01 게스트 지연 대응

공개 배포 `24f11b8c-e62f-4d87-9916-99df0607e089`, 빌드 10.75MiB. 상태 전송 15→30Hz, 방송 직렬화 공유, 350ms 지연 시 이동 정지만 수행하고 차징 취소는 2초로 분리. 새 KR/JP/TW 방에 동북아 배치 힌트 적용(강제 위치 보장 아님). 핑은 Unity 처리 큐가 아닌 브라우저 수신 시점에 계산한다. 브라우저 자체의 멈춤은 포함될 수 있다.

진단 주소: https://animal-football-arena.ragon--ower.workers.dev/unity/?debug=1
양쪽에서 새로고침 후 새 방으로 비교한다. 왼쪽 아래 핑/상태 수신 간격/서버 틱/브라우저 프레임 간격을 함께 확인한다. 브라우저 갱신 횟수는 Unity FPS가 아니다. 최대값은 누적값이므로 순간 지표와 함께 읽는다. 진단값은 서버로 자동 전송하지 않는다.

테스트 37개, Unity 빌드, 공개 2인/4인 동기화 및 실제 브라우저 팀전 이동/차징 통과. 상태 수신 중앙값 66→33ms 확인. 별도 소켓 RTT는 수정 후에도 36~116ms로 접속 간 차이가 있으며, 사용자 유선 PC에서의 400ms 급등은 아직 미재현/원인 미확정. 상세 측정은 `Validation/Network-latency-notes.md` 참고.

## 2026-12-01 입력 기록 재계산과 지연 재현

공개 배포 `00af5d91-a566-4c7c-96a2-d2ebdd5d238b`, 10.75MiB. 이동 입력 30Hz에 번호를 붙이고 서버 tick 완료 후 처리 번호를 응답한다. 클라이언트는 서버 위치에서 아직 확인되지 않은 입력만 재계산한다. 서버는 몰려온 이동 중 최신 것만 다음 tick에 반영하여 정지/방향 전환 유실과 입력 대기열 누적을 방지한다.

42개 서버/브리지 테스트, 실제 JS 서버 기록을 사용하는 Unity 지연 시나리오 5개 통과. 충돌 없는 이동의 평균 위치 오차는 RTT 100ms에서 기존 13.00→2.83, 200ms에서 23.45→2.83, 400ms에서 75.91→2.83 게임 단위. 400ms 막힘/몰림에서는 47.22→36.96이며 이후 실제 서버 위치로 수렴한다. 물리적인 RTT 개선 수치가 아니다. 상세 내용과 재현 방법은 `Validation/Network-reconciliation-notes.md`.

공개 서버에서 ACK=20, 뒤늦은 seq=19 무시, 정지 후 5개 상태 동안 위치 유지 확인. 기존 2인 클라이언트 접속/시작도 호환 확인. 실제 Unity 브라우저는 팀전 네 번째 좌석으로 참가해 이동·방향 전환·정지·박치기·대시·일반 스킬·궁극기 컷신/이후 조작을 확인했다. 해당 세션 표시 핑 약 37~38ms, 최대 39ms, 상태 수신 최대 46ms, 콘솔 오류 없음. 친구 PC 원격 재검증 및 상대/공 보간 개선은 남아 있다. 새로고침 후 새 방으로 테스트한다.

## 2026-12-01 4인 경기 및 클라우드 동접 부하 검증

운영 버전은 변경하지 않았다. `web/wrangler.loadtest.jsonc`로 같은 서버 코드를 별도 Worker `animal-football-loadtest` 및 별도 계정/방 Durable Object namespace에 배포했다. 테스트 배포 버전: `c602f992-107c-438f-9dc9-f53e9b9cadf4`. 계정 데이터는 분리되지만 Cloudflare 계정의 사용량 한도/청구는 공유한다. 모든 봇은 실행 종료 후 소켓을 닫았다.

실행: web 폴더에서 `node load-test.mjs 8 210 --full`, `node load-test.mjs 40 45`, `node load-test.mjs 200 230 --full`. 기본 대상은 테스트 Worker이며 운영 주소는 코드에서 거부한다. 회원가입/로그인/캐릭터 해금/방 생성/실제 WSS 입력을 사용하며 인증 우회는 없다. 계정 준비는 동시 8개로 제한하고 로그인만 인원수만큼 동시에 요청한다. 각 방은 4명, 팀전과 배틀로얄을 번갈아 구성한다.

| 동접 / 방 | 실제 경기 시간 | 동시 로그인 p95 | 입력 확인 p95 | 최대 수신 공백 | 연결 끊김 / 상태 불일치 |
|---|---:|---:|---:|---:|---:|
| 8명 / 2방 | 168초, 모두 종료 | 441ms | 152ms | 416ms | 0 / 0 |
| 40명 / 10방 | 45초, 중도 테스트 종료 | 1,281ms | 147ms | 330ms | 0 / 0 |
| 200명 / 50방 | 185초, 모두 종료 | 7,305ms | 150ms | 783ms | 0 / 0 |

네 동물, 네 궁극기, 박치기/차징/일반 스킬/득점이 모두 관측됐다. 200명 테스트는 200개 결과와 서버에 저장된 경기 횟수/코인 잔액까지 검증했다. 기능 검사는 통과했으나 지연 목표(로그인 p95 2초, 입력 확인 p95 200ms, 수신 p95 60ms 및 최대 250ms)는 미달이다. p95는 측정값의 95%가 그 값 이하라는 뜻이며 최악 지연을 숨기면 안 된다.

200명에서 핑 p95 142ms/최대 1,582ms, 입력 확인 최대 1,646ms. 테스트 프로그램 이벤트 루프 최대 374ms도 있어 모든 급등을 서버 원인으로 단정하지 않는다. 서버가 보고한 tick 간격은 33ms였지만 이는 전송 큐/회선까지 포함한 지표가 아니다. 테스트 PC의 기본 물리 연결은 100Mbps로 확인했으나 포화 여부는 측정으로 확정하지 못했다. 총 JSON 수신량 2,209.8MiB는 실제 회선 전송량과 같지 않다.

현재 로그인 등 계정 요청은 하나의 Accounts 객체 및 직렬 Promise 큐로 모인다. 다음 개선 후보는 계정 작업의 분산/직렬 구간 축소이며, 비밀번호 해싱 강도를 낮추지 않는다. 순간 지연은 여러 부하 발생기/회선과 시간대별 기록으로 분리 검증해야 한다. 이번 결과는 수천 명 또는 장시간 운영을 보장하지 않으며, 봇은 Unity 렌더링을 하지 않으므로 휴대폰 네 대의 프레임 성능 검증을 대체하지 않는다.

원본 측정: `Validation/load-test/cloud-*.json`. 통합 판정: `Validation/load-test/summary.json`. 초기 원본의 `pass`는 기능 성공을 뜻했다. 통합 판정의 `functionalPass`/`latencyPass`를 구분해서 읽는다. 최신 부하 스크립트는 두 조건 모두 통과해야 전체 `pass`를 표시한다.

## 2026-12-01 자동 매칭

공개 배포 `7e8d9485-5d36-4c62-8a4f-20e2e17a9aff`, 압축 Unity 빌드 10.76MiB. 로그인 → 온라인 대전 → 자동 매칭 → 매칭 시작. 대기자 네 명이 모이면 서버에서 2대2/배틀로얄을 각각 50% 확률로 선택하고 좌석(팀)을 섞는다. 매번 독립 추첨이므로 같은 모드가 연속해서 나올 수 있다. 1대1은 친구 탭의 방 코드 방식으로 제공한다. 기존 사설 방 API의 다인 모드 호환은 유지한다.

실제 접속자 네 명이 필요하며 인원 부족을 봇으로 채우지 않는다. 대기 중 인원/시간 표시 및 취소 지원. 로그인과 캐릭터 소유권 확인, 동일 계정 중복 대기 방지, 배정받은 계정만 자동 경기 입장 가능. 참가자 연결 실패 시 30초 후 실패 안내를 받고 다시 매칭할 수 있다. 이번 구현은 실력 점수 제한 없는 일반 매칭이며, 티어/점수/배치 경기와 파티 매칭은 아직 추가하지 않았다.

검증: Node 46개 통과, Unity FourPlayerValidation 및 WebGL 빌드 성공. 별도 테스트 배포에서 실제 브라우저로 로그인/대기 1명/취소/친구 탭/재매칭을 확인하고 인증된 테스트 클라이언트 세 명을 연결하여 2대2 자동 입장 및 로비 복귀, 콘솔 오류 없음을 확인했다. 공개 배포에서는 인증된 클라이언트 8명을 두 방으로 나눠 팀전과 배틀로얄 모두 ready/start/state를 수신했다. 취소 후 재참가와 타인 방 입장 거부(403), 기존 친구 1대1도 통과했다. 실제 친구 네 명/휴대폰 조합의 조작감 및 대규모 매칭 대기열 부하는 별도 검증이 필요하다.

재현: web 폴더에서 `node --test tests/*.test.mjs`, `node matchmaking-smoke.mjs`(기본 별도 테스트 서버). 운영 검사는 `AF_ORIGIN=https://animal-football-arena.ragon--ower.workers.dev` 설정 후 실행한다. 테스트 계정을 생성하므로 일반 접속 확인만 필요하면 브라우저로 진행한다.

## 2026-12-01 로그인 가독성

캐릭터와 로그인 창을 나란히 배치하던 화면을 중앙의 큰 로그인 카드로 변경했다. 입력칸 480×62 → 880×92, 입력 글씨 36 기준 단위, 로그인/회원가입 버튼 420×94를 나란히 배치한다. 844×390 가로 화면에서 입력칸은 약 452×47 CSS px, 입력 글씨는 약 18px가 된다. 실제 표시 크기는 화면 비율에 따라 달라진다. 게임/로비 Canvas 배율은 변경하지 않는다. 로그인 안내는 별도 AuthStatus로 분리하여 매칭 설명이 로그인 화면에 표시되지 않도록 했다.

이번 변경은 가로 로그인 화면의 크기 개선이다. 세로 로그인 및 Android 소프트 키보드의 화면 가림/스크롤은 별도 작업이며, 데스크톱 브라우저의 작은 뷰포트 검사는 실제 휴대폰 키보드 검사를 대체하지 않는다.

공개 배포: `11bb55ff-1678-4372-93b4-ca552abc6b79`, 압축 빌드 10.76MiB. Unity 빌드 성공. 별도 시험 서버의 844×390 브라우저에서 입력/안내 크기, 빈 입력 오류 두 줄 표시, 정상 로그인 후 로비 진입 및 로그아웃 복귀를 확인했다. 브라우저 콘솔 오류 없음. 공개 HTML이 새 빌드를 참조하고 WASM이 정상 Brotli 헤더로 응답함을 확인했다.

## 2026-12-01 닉네임과 대결 소개

새 계정과 nicknameSet 플래그가 없는 기존 계정은 로그인 후 한 번 닉네임을 설정한다. 인증된 `/api/profile/nickname`에서 NFC 정규화, 앞뒤 공백 제거, 문자/숫자/밑줄 2~10자 검증 후 계정에 저장한다. 다른 계정 ID를 보내도 본인 계정만 수정하며, 동일 이름 재요청은 성공하되 설정 완료된 이름의 변경은 거절한다. 중복 닉네임은 허용하고 계정 식별은 기존 고유 ID를 사용한다. 재로그인 시 저장한 이름을 유지한다.

서버 prepare 메시지에 mode, introSeconds=3.6, 실제 참가자 roster(id/side/name/animal)를 추가한다. Unity는 해당 roster로 대각 분할 배경, 동물 슬라이드 입장, 이름표, VS/4P 팝 효과와 효과음을 보여준 뒤 ready를 전송한다. 서버는 전원의 ready 전까지 loading 상태이며 경기 시계가 흐르지 않는다. 준비 중 취소/새 연결 시 이전 ready 코루틴을 중단한다. 경기 도중 재접속은 즉시 start를 받아 대결 연출을 반복하지 않는다. 구버전 클라이언트의 즉시 ready는 호환을 유지한다.

2대2의 표시 순서는 좌석 0·2 / 1·3으로 팀을 묶는다. 배틀로얄은 서·동·북·남 좌석 순서이며, 내 이름표는 노란색이다. 티어/점수는 아직 구현하지 않았으므로 대결 화면에 임의 등급을 표시하지 않는다. 이미지·효과음은 기존 리소스를 사용하며 영상 파일은 추가하지 않았다.

검증: Node 48개, Unity IdentityIntroValidation(닉네임 설정 화면/세 모드 이미지/팀 순서/시작 시 닫힘), 별도 서버 identity-smoke(닉네임 재로그인 유지/실제 참가자 이름·동물/3.6초 준비 대기/120초 경기 시계 보존).

공개 배포 `106113d7-7b9a-48c1-8d2e-04efd78ae3bf`, 압축 빌드 10.77MiB. 시험 서버의 실제 브라우저에서 기존 계정 로그인 → 닉네임 설정 안내 → 빈 이름 거절 → 한글 이름 저장 → 로비 반영 → 4인 자동 매칭 → 팀 대결 연출 → 경기 진입/인게임 이름표 → 로그아웃을 확인했다. 콘솔 오류 없음. 공개 배포 전파 후 identity-smoke와 deployment-smoke 통과. 배포 직후 이전 방 코드 버전이 잠시 응답했으며 전파 후 새 방으로 재검증했다. Android 실제 키보드 입력/휴대폰 네 대 동시 화면은 별도 확인이 필요하다. 미리보기: `Validation/Nickname-Setup.png`, `Validation/Match-Intro-duel.png`, `Validation/Match-Intro-teams.png`, `Validation/Match-Intro-royale.png`.
## 2026-12-01 모바일 HUD·빠른 매칭·경기 결과 개선

공개 배포 `cdcdb4be-3508-4a47-9267-1fcc10e17eb9`, 압축 Unity 파일 10.77MiB. 로비의 빠른 매칭을 누르면 바로 4인 대기열에 들어가며 친구와 1대1은 별도 버튼으로 분리했다. 모바일/높이 700px 이하 화면에서는 조작 버튼과 조이스틱을 재배치하고 조작 설정에서 크기·안쪽 여백·불투명도를 각각 3단계로 바꿀 수 있다. 기기에 저장하며 설정 중 이동·공격 입력을 막되 온라인 경기 시계는 계속 흐른다.

결과 화면은 경기 HUD를 숨기고 참가자 카드, 팀별 승패 또는 배틀로얄 순위·득실점, 보상, 다음 동물 해금까지 필요한 재화를 표시한다. 잔액은 서버 계정 갱신 성공 후 표시한다. 자동 경기의 다시 매칭은 즉시 대기열에 등록하고 친구 경기는 친구 대전 메뉴로 돌아간다.

검증: Unity PlayFlowValidation과 WebGL 빌드 성공. 844×390 테스트 브라우저에서 로그인, 빠른 매칭, 인증된 QA 클라이언트 3명과 120초 배틀로얄 진행, 조작 설정 변경, 결과 카드 및 실제 150→190 C 잔액 갱신, 다시 매칭 후 1/4 대기, 취소, 친구 메뉴 분리, 로그아웃을 확인했다. 브라우저 콘솔 오류 없음. 2대2 결과는 Unity 검증 이미지로 확인했다. 공개 deployment-smoke에서 Unity 파일/Brotli 헤더, 로그인, 두 WSS 클라이언트 ready/start/state 통과. 실제 Android Chrome의 터치·진동 및 휴대폰 네 대의 성능 검증은 별도 필요하다. 이번 변경은 네트워크 지연 해결을 의미하지 않는다.

검증 이미지: `Validation/Flow-Lobby.png`, `Flow-Compact-HUD.png`, `Flow-Team-Result.png`, `Flow-Royale-Result.png`.

## 2026-12-01 선택형 튜토리얼

공개 배포 `9c67db6b-2eff-4605-a2e5-0062e8bb6182`, 압축 빌드 10.78MiB(이전 대비 약 11KB 증가). Unity 단계 전환 검사 및 WebGL 빌드 성공. 시험 서버 844×390 브라우저에서 첫 안내 건너뛰기→자동 매칭, 취소, 연습 메뉴 재진입, 실제 키 입력으로 다섯 단계 완료, 펭귄 선택 복원, 중도 나가기, 새로고침·재로그인 후 안내 비반복을 확인했다. 재화 190 C와 전적 3전이 유지됐고 콘솔 오류는 없었다. 공개 deployment-smoke의 파일·로그인·WSS 연결 검사도 통과했다. 실제 Android 터치 조작 검증은 별도로 필요하다.

로그인·닉네임 설정 후 최초 로비에서 바로 플레이 / 조작 배워보기를 선택한다. 바로 플레이는 자동 매칭으로 연결되며 닫기는 로비에 남는다. 안내 선택 기록은 계정 ID별 PlayerPrefs로 이 브라우저에 저장한다(다른 기기 또는 사이트 데이터 삭제 후 다시 안내 가능). 완료 여부로 기능을 제한하지 않는다. 연습하기에서는 AI 자유 연습 / 조작 배워보기를 항상 선택할 수 있다.

튜토리얼은 별도의 로컬 Tutorial 모드로 염소를 사용한다. 이동 → 차징 박치기로 접촉 → 오른쪽 골대 득점 → 일반 스킬 → 궁극기 순서이며 AI 방해와 제한 시간이 없다. 단계별 다시 배치 및 나가기 지원. 완료/중단 시 이전 선택 동물로 복원한다. 경기 보상·전적을 지급하거나 변경하지 않는다. PC 박치기는 Q, 대쉬는 Space이며 터치 버튼도 동일하게 사용할 수 있다. 새로운 영상이나 이미지 다운로드는 추가하지 않았다.

## 2026-12-01 닉네임·골대 색상

공개 배포 `a3f93d13-57ba-4bfb-a546-4b502dca3394`, 압축 10.77MiB. TeamIdentityValidation에서 1대1/2대2/배틀로얄 참가자 이름, 로컬 표시, 팀 관계와 닉네임·골대 색상 일치를 검사했다. 시험 서버 844×390 브라우저에서 실제 그림 머리 위 작은 이름표와 이동/박치기 중 위치 추적, 골대 소유자 및 동일 색상을 확인했다. 콘솔 오류 없음. 공개 deployment-smoke의 파일/Brotli·로그인·WSS 검사 통과. 실제 안드로이드 실기기 검증은 별도 필요하다.

캐릭터 이름표는 작은 글씨(기준 20, 긴 이름 최소 16)로 한 줄 표시하며, 내 선수에는 ‘나 ·’를 붙인다. 투명 여백을 제외한 그림 상단을 기준으로 글자 영역 하단에 4 기준 단위의 간격을 둔다. 이동·공격·엎드린 자세에서도 몸을 덮지 않도록 위치를 계산하고 화면 가장자리에서 잘리지 않도록 보정한다. 렌더러 목록은 캐릭터 교체 시 캐시한다. `Tools/generate_nameplate_bounds.py`가 알파값 40 초과 영역을 분석해 `NameplateArtBounds.cs`를 생성하므로 그림 교체 시 재실행한다. 런타임 텍스처 읽기나 매 프레임 배열 생성은 하지 않는다.

2대2는 좌석 0·2 민트 / 1·3 코랄, 1대1은 민트 / 코랄, 배틀로얄은 서 민트·동 코랄·북 파랑·남 노랑이다. 각 선수 닉네임과 지킬 골대에 같은 색을 적용한다. 팀전 골대에는 우리/상대 골대, 개인전에는 소유자 닉네임과 내 골대 표시를 붙인다. 머리 위의 배틀로얄 득실점 숫자는 제거하여 이름을 읽기 쉽게 했다.

## 2026-12-01 득점·결과 연출

공개 배포 `7bd3400f-0244-456c-9f98-e4dfc85c12b7`, 압축 빌드 10.77MiB. Node 49개 통과. GoalPresentationValidation에서 팀 동료 득점자/자책골/접촉자 없음, 배틀로얄, 팀 승리 카드, 로컬 득점 이벤트를 검사하고 WebGL 빌드 성공. 이미지: `Validation/Goal-Team-Scorer.png`, `Goal-Royale-NorthScorer.png`, `Goal-Winning-Team-Result.png`. 시험 서버 844×390 브라우저에서 로그인, 튜토리얼 차징 적중·득점 후 위치 초기화와 로비 복귀, 콘솔 오류 없음을 확인했다. 해당 백그라운드 브라우저에서는 입력·프레임 반영이 느려 짧은 득점 배너의 시간감은 실기기 재확인이 필요하다. 배너·결과 카드 시각 검사는 Unity 캡처 기준이다. 공개 deployment-smoke에서 파일/Brotli, 로그인, WSS ready/start/state 통과.

득점 배너에 마지막 공 접촉 선수의 닉네임/동물 얼굴, 팀 색상 GOAL·하단 선·종이 조각, 갱신 점수를 표시한다. 팀전 자책골은 실제 접촉자를 ‘자책골’로 구분하며 접촉자가 없으면 임의의 선수를 득점자로 만들지 않는다. 서버 goalToucher 필드를 추가하되 점수·순위·보상 계산은 유지한다. 로컬 연습에서도 접촉자와 득점 이벤트 정보를 기록한다. 동서남북 골대 모두 짧은 크기 진동을 적용한다. 기존 득점 정지 1.6초 안에서 연출하며 추가 대기나 네트워크 입력 잠금은 없다.

결과 화면은 승리 선수 카드의 WINNER 표시와 기존 축하 동작, 카드 순차 등장/팝 효과, 0.65초 뒤 보상 등장 및 숫자 증가로 연결한다. 2대2 승리 팀 두 명을 모두 표시하며 임의 MVP나 추가 보상은 생성하지 않는다. 기존 효과음과 이미지, UI 도형을 재사용한다.


## 2026-12-01 시안 기반 스타디움 로비

공개 배포 c50ee20e-75db-441e-a433-add742e058f2. 최종 압축 빌드 11.03MiB (이전 10.77MiB). 배경 1024, 로고 512 최대 텍스처 크기로 제한하여 초안 13.32MiB에서 축소했다. 원본 그림은 Resources/Lobby에 보관하며 런타임은 압축 임포트한다. 둥근 패널/버튼은 재사용하는 작은 9-slice 텍스처 2개로 만든다.

StadiumLobby가 기존 home UI를 재구성한다. 스타디움, 단상, 로고, 프로필/재화, 선택 선수, 빠른 매칭, 친구 1대1, 선수 선택, 상점, 선택형 연습, 추가 연습 메뉴를 연결했다. 기존 시작/매칭/상점 화면 디자인 자체는 이번 변경 범위가 아니다. 신규 그림 생성 방식과 프롬프트는 Design/Lobby-Art-Prompts.txt에 기록했다.

StadiumLobbyValidation의 실제 프로필 표시, 선수 UI 연결, 선택창/추가 메뉴 검사와 최종 WebGL 빌드 통과. Validation/Stadium-Lobby.png, Stadium-Character-Picker.png, Stadium-Extras.png는 최종 Unity 캡처다. 시험 서버 844x390 브라우저에서 로그인, 실제 재화/닉네임 표시, 펭귄 선택 반영, 매칭 진입/취소, 상점 진입 확인 및 콘솔 오류 없음. 브라우저에서 누락된 삼각형 글리프는 ASCII 화살표로 수정하고 최종 빌드 캡처로 확인했다. 최종 공개 deployment-smoke에서 HTML/Brotli, 두 계정 로그인 및 WSS ready/start/state 통과. 실제 안드로이드 Chrome의 터치/첫 로딩 시간 측정은 별도 확인이 필요하다.

## 2026-12-01 인트로·제목 연출

공개 배포 e79ff451-8690-45f1-be9d-2d86d9e53e3a, 압축 11.04MiB. OpeningPresentation은 기존 로비 배경/로고를 공유하며 네 동물의 순차 등장, 공 이동/확대, 로고 착지, 짧은 화면 흔들림과 단발 색종이 24개를 표현한다. 4.2초 이후 터치/키보드 접속 안내가 나타나고 기존 Continue/Skip/ShowTitle 시계를 공유한다. 동영상이나 신규 이미지 다운로드는 추가하지 않았다.

OpeningValidation에서 동작/충격/제목 상태 캡처, 건너뛰기 표시, 접속 터치 영역, 초기화 검사 통과. WebGL 빌드 성공. 시험 서버 844x390에서 터치 및 Enter로 로그인 전환, 제목 복귀 확인. 최종 공개 서버에서 같은 화면 크기의 배경 여백 보정과 제목 표시/콘솔 오류 없음 확인. Validation/Opening-Action.png, Opening-Impact.png, Opening-Title.png는 Unity 캡처. 실제 Android 기기의 프레임 속도와 로딩 시간은 별도 확인 필요.

## 2026-12-01 확정 염소 궁극기 컷인

공개 배포 b6607ec9-cc9e-4971-9d67-d5f49b456e26, 압축 11.19MiB. Design/Goat-Ultimate-Approved-Concept.png를 Resources/Cutins/goat-approved.png로 복사하고 최대 1024, 압축 텍스처로 임포트했다. 확정 그림 전체(일러스트 경기장 포함)를 비율 유지하여 표시한다. 레이어 재생성 없이 그림 한 장으로 등장/퇴장한다. 이전 염소 이미지/텍스트/속도선을 숨기며 다른 동물은 기존 연출로 복원한다. 0.7초 정지 시간과 판정/네트워크 로직은 변경하지 않았다.

ApprovedCutinValidation에서 그림 연결, 중복 텍스트 제거, 다른 동물 표시 복원, 퇴장 알파 검사 통과 및 WebGL 빌드 성공. Unity 캡처 Validation/Goat-Approved-Cutin.png. 공개 deployment-smoke에서 HTML/Brotli, 로그인, WSS ready/start/state 통과. 실기기의 궁극기 발동 타이밍 및 프레임 검증은 별도 확인 필요.

## 2026-12-01 컷인 가장자리 보정

공개 배포 5b600dd6-5772-4ca6-a96e-df9d3d4ecbe6, 11.18MiB. 염소 컷인 루트를 캔버스 전체에 stretch하고 합성 그림을 사방 12 기준 단위 밖까지 표시한다. 고정 1400x760 비율 맞춤에서 드러났던 내부 가장자리와 좌우 이동을 제거하고 전체 fade만 적용한다. 화면 비율에 따라 합성 그림은 가로세로 맞춤되며, 승인된 얼굴과 글자는 안전 영역 내에 남는다. 다른 동물로 전환 시 원래 anchors/position/size 복원. 전체 앵커/overscan, 다른 동물 복원, 퇴장 fade 검사와 Unity 캡처 및 WebGL 빌드 통과. 공개 접속 smoke 통과. 실기기 시각 확인은 별도 필요.

## 2026-12-01 투명 컷인 및 등장 연출

공개 배포 3fcddbac-9d15-4f66-bf2d-9fc8e1f004d5, 압축 11.17MiB. 시안의 가짜 경기장을 image_gen으로 제거한 RGBA 그림으로 교체했다(완전 투명 픽셀 약 31.4%, 모서리 alpha 0). Resources/Cutins/goat-approved.png, 제작 프롬프트 Design/Goat-Transparent-Prompt.txt. 원본 확정 시안은 Design에 보존.

실제 경기장/UI를 유지하고 어둡게 25% 덮은 위에 투명 컷인을 겹친다. RectMask2D로 왼쪽에서 0.16초 reveal, 0.24초 확대 안착, 마지막 0.13초 우측 이동 및 fade. 기존 freeze 0.7초 및 서버 판정 유지. 이미지 자체는 한 장이며 얼굴/글자를 독립 애니메이션하지 않는다. 투명 위아래 영역과 화면 높이 86% 배치로 실제 UI가 보인다.

Unity 검증 및 WebGL 빌드 성공, 실제 경기장과 UI가 보이는 Validation/Goat-Transparent-Cutin.png 및 등장 중 Goat-Cutin-Entrance.png 확인. 다른 동물 복원 및 fade 검사 통과. 공개 deployment-smoke HTML/Brotli, 로그인 및 WSS 통과. 실제 휴대폰 애니메이션 시간감은 별도 확인 필요.

## 2026-12-02 컷인 화면 비율 및 배경 암전

공개 배포 5237f3c3-20b3-4ec7-8564-242e59cea92f, 압축 11.16MiB. 승인 그림 preserveAspect=true로 원본 비율 유지, 화면 높이 86% 범위에 맞춘다. 남는 폭은 CutinPanelWings가 원본 가장자리 텍스처 열을 이어서 채우며 캐릭터는 늘리지 않는다. 배경 Image 암전을 25%에서 최대 62%로 강화하고 컷인 아래에만 적용한다. 844x390 및 1920x1080 Unity 캡처 확인: Validation/Goat-Cutin-Mobile.png, Goat-Cutin-PC.png. Unity 상대(side 1) 궁극기 UpdateHud 표시, 암전, 비율 유지, 타 동물 복원 검사 및 WebGL 빌드 통과.

### 상대 궁극기 동기화 검증
web/tests/ultimate-sync.test.mjs 7개 통과. 1대1/2대2/배틀로얄에서 0/1번 발동자의 상태를 모든 참가자에게 동일하게 전달하고 freeze 중 선수/공/경기 남은 시간 정지, 해제 후 사탄화 실행 확인. 실제 로컬 WebSocket 두 연결에서도 상대 발동 컷인/정지/재개 및 동일 상태 프레임 수신 확인. Unity OnlineMovement는 freeze 상태에서 예측을 중단하고 ArenaUI는 발동자 side와 관계없이 컷인을 표시한다. 공개 deployment-smoke 통과. 서로 다른 실제 휴대폰/PC의 영상 동시 확인 및 WAN 지연에서의 체감 시차는 이번 검증 범위 밖이다.

## 2026-12-02 컷인 독립 레이어

공개 배포 47b7bf2b-eef0-4716-9af1-ac68d3ac7ab3, 압축 11.45MiB. ApprovedGoatCutin은 합성 그림/양끝 확장 구조를 제거하고 Continuous ribbon(단일 연속 UI mesh), Speed effects(mesh), Goat character(투명 스프라이트), Skill lettering(투명 스프라이트)로 구성한다. 염소는 .035초부터 등장, 글자는 .13초부터 찍히며 패널은 .14초에 펼쳐진다. 서로 독립된 모션이지만 패널은 한 장이므로 경계 불일치가 없다. 가로세로 비율을 유지하는 안전 구도 내에서 얼굴/글자 배치. 배경 암전과 freeze .7초 및 네트워크 판정 유지.

확정 합성 원본은 Design에 보존, 기존 투명 합성 PNG는 Design/Goat-Transparent-Composite.png로 보관하여 Resources 중복 로딩 제외. 새 자산 Resources/Cutins/goat-character.png, goat-title.png. 생성 도구 및 정확한 프롬프트 Design/Goat-Layer-Prompts.txt.

Unity 모바일/PC 및 .06/.15/.30/.60/.66초 중간 프레임 캡처 검사, 상대 컷인 표시/다른 동물 복원/fade 검사 및 WebGL 성공. Validation/Goat-Layers-*.png, Goat-Cutin-Mobile.png, Goat-Cutin-PC.png. 공개 deployment-smoke 통과. 실제 모바일 영상의 체감 타이밍은 별도 확인 필요.

## 2026-12-02 펭귄 궁극기 레이어 컷인

공개 배포 b674d02a-7427-4f7d-b3c7-a5563f8fea2c, 압축 11.55MiB (+0.10MiB). 기존 독립 레이어 구조에 펭귄 전용 포즈, 파란 단일 패널, 얼음 결정, 청색 분신 두 개를 적용. 스킬명 황제펭귄/슛은 2줄 Unity Text로 선명도 유지. 캐릭터 Resources/Cutins/penguin-character.png, 생성 프롬프트 Design/Penguin-Cutin-Prompts.txt. 글자 생성 초안은 사용하지 않음.

PenguinCutinValidation에서 상대 펭귄 발동, 스킬명, 원본 비율, 얼음 색상, 염소↔펭귄 전환 및 기존 타 동물 복원 검사 통과. 모바일/PC 및 5개 중간 프레임 확인. Validation/Penguin-Cutin-Mobile.png, Penguin-Cutin-PC.png, Penguin-Layers-*.png. 염소 검증과 WebGL 성공. 궁극기 동기화 테스트 13개 통과(염소/펭귄 x 3모드 x 2발동자 + 실제 로컬 WebSocket), 펭귄 정지 후 투사체2개 생성 확인. 공개 deployment-smoke 통과. 실기기 체감 타이밍과 WAN 시차는 별도 플레이 검증 필요.

## 2026-12-02 Rabbit layered ultimate cutin
- Production version: 47379ba3-ddc2-41de-ab8f-35b5bcaeb0da; compressed package 11.69 MiB.
- Rabbit transparent kick pose, continuous amber ribbon, yellow lightning, native skill title, upward arrival and shared backdrop dimming. Existing 0.7s timing/range/gameplay retained.
- Unity goat/penguin/rabbit preview assertions passed; rabbit mobile 844x390 and PC 1920x1080 captures inspected; five animation phases generated.
- Existing 13 goat/penguin network regression tests passed. These are not rabbit-specific WAN latency or physical Android visual tests.
- Production smoke: Unity HTML/Brotli, two account logins and two WebSocket clients ready/start/state passed.

## 2026-12-02 Giraffe layered ultimate cutin
- Production version: 4b20dbf1-ff73-40c6-a80f-48aa7e4d268e. Compressed package: 11.82 MiB (+0.13 MiB).
- New transparent prone giraffe illustration, continuous green ribbon, animated wind arcs, separate two-line title and rotational entrance. Existing gameplay/freeze unchanged.
- Unified four-character routing; removed duplicate rabbit instance and obsolete legacy streak allocations.
- Four Unity cutin validations passed; giraffe 844x390 and 1920x1080 renders visually inspected, five animation phases captured.
- 19 network tests passed, including giraffe freeze/cutin/resume for both caster seats in duel/teams/royale. These are automated tests, not physical Android or WAN visual timing checks.
- Production smoke passed: HTML/Brotli, two account registrations/logins, two WebSocket clients ready/start/state.
- Built-in image_gen asset and exact prompt: Design/Giraffe-Cutin-Prompts.txt.

## 2026-12-02 Skill rules rework
- Deployment 7aae1251-c91d-4709-8dff-c57ed920fc86; compressed Unity package 11.83 MiB.
- Unity offline and authoritative server: goat ram/giraffe neck slice cause .55s tumble and .95s stun; goat ultimate horizontal only and carries enemy players to wall; all ultimates resist hit stun/knockback while active; penguin slide emits 4.5s ice every .1s.
- Rabbit dash button spends three stocks with .24s minimum gap, all three refill nine seconds after final stock; skill input disabled, UI displays recharge and dash stock count.
- Ultimate protection begins after successful activation; already stunned characters still cannot activate. Penguin protection lasts projectile lifetime; rabbit through aim/flight. Existing freeze .7s retained.
- All 81 Node tests pass, including updated legacy expectations and new carry/order/team/immunity/ice/dash checks. Unity SkillReworkValidation passed equivalent simulation cases and mobile rabbit UI assertion/capture.
- Production smoke passed Unity/Brotli headers, account login and two WSS clients ready/start/state. Physical device gameplay/WAN feel has not been manually tested.

## 2026-12-02 Stronger ice slowdown
- Version e5170e80-2bcb-41f6-851f-fb7ef00b0836; package 11.83 MiB.
- Both authoritative JS and Unity: ordinary/charging ice steering acceleration 480 -> 240; direct speed 60 -> 30. Existing inertia/damping preserved; skill movement unchanged.
- 35 relevant Node tests and Unity SkillReworkValidation passed. Production HTML/Brotli, login and two-client WSS smoke passed.

## 2026-12-02 Penguin-owned ice boost
- Version a4d840e7-bc30-4ae4-9c2c-ad08ff4c3cd2; Unity compressed 11.83 MiB.
- Ice carries owner player ID for slide and ultimate trails; duration 7s (was 4.5). Existing 90-patch safety cap retained.
- Penguin on own patch bypasses slow and gets 1.35x ordinary/charge/slide movement; own patch wins overlap with foreign ice. Other players, including other penguins, retain slowdown. Dash/ultimate movement unchanged.
- All 82 Node tests and Unity skill/owner-speed/lifetime validation passed. Production smoke passed HTML/Brotli, two accounts and WSS ready/start/state.

## 2026-12-02 Living stadium lobby
- Version a04d7ab1-8bc7-4157-83c4-1eaf181d25db. Compressed Unity 11.84 MiB (+~0.01 MiB).
- Procedural drifting cloud layer and waving cloth flags, breathing/greeting/occasional preparation hop with football response, staggered .8s entry. No additional raster/video assets.
- Ambient canvas sits behind UI and has no raycaster; decorations have raycastTarget false. Entry CanvasGroups enable interaction near completion. Settled controls stay fixed. Updates stop when lobby is inactive, entry restarts on return.
- Unity validation passed live profile/hero, cloud motion, stationary settled play control, nonblocking decorations, picker/extras interactions. Captured mobile 844x390 and PC 1920x1080 plus five entrance/idle frames, visually inspected.
- Production HTML/Brotli, two account logins and WSS ready/start/state smoke passed. No physical Android frame-time measurement performed.

## 2026-12-02 Match introduction polish and solo preview
- Version 0a84a03c-e9fb-4bc4-b12d-e147006f71a2; package 11.83 MiB. Reuses existing cutin character sprites; no new raster/video assets.
- Staggered angled player cards, animated background streaks, character idle movement, gold local-player marker, team grouping, four royale colors/goal labels, VS impact then countdown/audio.
- Existing prepare/ready/start timing unchanged; waiting caption after countdown and immediate removal on authoritative start.
- Lobby More > Match intro preview opens local example roster only, with replay/mode toggle/close; does not connect or send ready/matchmaking requests. Example banner distinguishes demo roster.
- Unity nickname/roster/order/art/hide-on-start checks passed for duel/teams/royale. Mobile and PC snapshots plus intermediate frames inspected. Preview close verified. 13 identity/matchmaker/mode tests passed; production HTML/login/two-WSS smoke passed.
- Preview screenshots: Validation/Match-Preview-Teams.png and Match-Preview-Royale.png. Physical four-device timing not tested.

## 2026-12-02 Kickoff, goal celebration and match results
- Deployed version 12dd5fd1-dcae-4e18-b8a6-b1c61eb6fa35; compressed Unity 11.84 MiB.
- Authoritative three-second on-field countdown above center ball for match start and after each goal. Countdown freezes movement, actions and match clock on server and Unity. Removed duplicate pre-field countdown.
- Goal celebration lasts 1.6s, uses pooled sparks and ring at scoring goal, supported-device vibration and screen impact; then all players and ball reset before 3/2/1/GO. Covers all four royale goals.
- Victory uses green/gold, confetti and bouncing winner portraits; defeat uses cool blue and quieter motion; draw and royale ranking supported. Existing actual rewards and roster retained.
- All 85 Node tests passed. Unity round-flow validation and Web build return 0. Final result screenshots checked including 844x390 teams. Production HTML/Brotli, two separate logins and two WSS clients ready/start/countdown/resume checks passed.
- Screenshots: Validation/Result-Victory.png, Result-Defeat.png, Result-Team-Mobile.png, Result-Royale.png, Kickoff-3.png and Goal-Fireworks-0.png through -3.png.
- Physical Android haptic behavior and simultaneous four-device visual timing were not manually tested.

## 2026-12-02 User-provided Sounds integration
- Deployed 9e657988-70d5-4535-9e38-3a28339c9423. 20 original MP3s, 5,987,385 bytes (5.71 MiB), copied to external StreamingAssets/Audio by build preprocessing. Initial data excludes audio; packaged total 17.56 MiB, core approximately 11.85 MiB.
- Screen-driven intro/lobby/shop/search/roster/match music, fade switching, temporary music ducking; click, bump, dash, goal, countdown, kickoff/finish whistle, cutin and animal voice/action cues. Existing strength-sensitive impact feedback and missing-character fallback retained.
- Runtime loader sequentially warms short cues and loads each music track on demand, caches decoded clips, never blocks match start. Online snapshot replacement does not reset sound deduplication state.
- Unity build return 0. Runtime play-mode test decoded all 20 external MP3s via UnityWebRequest, dispatched cues and verified active lobby/shop/match AudioSource routing. Editor SearchDatabase startup emitted an unrelated indexing exception; audio test passed and no GameAudio errors appeared.
- Production all 20 audio URLs HTTP 200, audio MIME and SHA256 content match; HTML/Brotli, two accounts and WSS countdown/resume smoke passed.
- Physical Android listening/volume balance and browser autoplay behavior not manually auditioned. Browser first interaction may be needed to enable audio.
- Mapping and tuning: Design/SOUND_MAPPING.md. Originals in Sounds unchanged.
