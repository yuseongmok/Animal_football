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

## 2026-12-04 문어 캐릭터 추가

- 다섯 번째 선수 문어 추가. 상점 해금 600 C, 모션 연습에서 바로 선택 가능.
- 전방 촉수로 첫 공/적 하나를 당김. 8초 쿨타임, 약 260 범위, 포획→회수→해제.
- 먹물 폭발은 0.7초 공통 궁극기 컷인 후 전방으로 분사. 상대/공 밀치기와 적 시야 1.5초 방해.
- 네 가지 실제 그림 자세(기본/촉수/볼 부풀리기/먹물 발사), 곡선 촉수 및 빨판, 분사·반동, 보라색 연속 배너 컷인.
- 아군과 궁극기 보호 상태 제외. 먹물 화면은 피격한 로컬 플레이어에게만 적용하며 조작 영역은 남김.
- 한 PC를 공유하는 로컬 2인 플레이에서는 상대 화면만 따로 가릴 수 없으므로 화면 가리기만 생략.
- 서버 자동 검사 102개 통과: 해금 잔액·영속성·중복 구매, 촉수 판정·해제·동시 포획, 먹물 방향·아군·면역·만료, 2인/4인 방 컷인 정지 동기화 포함.
- Unity 룰 검사 및 실제 Play Mode 검사 통과: 로비/상점 선택, Animator 자세, 포획 회수, 컷인, 먹물 분사와 화면 효과 만료.
- PC 1920x1080 / 모바일 비율 844x390 컷인 캡처 검사. 실제 안드로이드 기기 및 친구와의 온라인 체감 테스트는 별도 필요.
- 새 그림은 내장 이미지 생성 도구로 제작. 설정·출처 요약: Design/Octopus-Art-and-Gameplay.txt.
- 경기장/기존 UI를 유지하고 컷인 뒤 배경만 어두워짐. 캐릭터 이미지는 종횡비 유지, 배너는 화면 밖까지 연결.
- Unity 빌드는 .tmp/UnityValidation에서 진행. 원본 Unity 편집기는 종료하지 않음.
- 최종 빌드 및 배포: c431ed6d-6ff6-4d69-8657-136ab6d1c5f4.
- 핵심 첫 로딩 파일: 12,784,344 bytes (약 12.19 MiB). 전체 배포 약 17.92 MiB, 이전 17.56 MiB 대비 약 0.36 MiB 증가.
- 최종 Play Mode 재검사 통과. 촉수로 잡은 공은 바닥 높이 유지하며 토끼 공중 조준 오프셋을 적용하지 않음.
- 배포 후 최신 HTML/4개 빌드 파일 HTTP 200, Brotli 인코딩, 계정 API 정상 응답 확인.
- 실제 실행 캡처: Validation/Octopus-Pull-Live.png, Octopus-Ink-Live.png, Octopus-Cutin-Live.png, Octopus-Ink-Receiver-Live.png, Octopus-Shop.png.

## 2026-12-04 문어 촉수/먹물 개선

- 촉수: 사거리 260→360, 판정 반폭 12→32(+대상 반경). 표시 가이드도 길이/폭에 맞게 수정.
- 대상은 문어 앞에서 정지하지 않고 뒤쪽 65 위치까지 끌려온 뒤 당긴 방향으로 발사.
- 상대 속도 850, 기절 0.7초, 구르기 0.55초. 공 속도 1050. 중단/이탈 시에는 던지지 않고 안전하게 포획 해제.
- 먹물: 화면 전체에 14개의 분산된 불규칙 곡선 얼룩. 내부 알파 1(완전 불투명), 총 1.5초 중 마지막 0.18초에 사라짐.
- UI 보호: 조이스틱, 4개 액션 버튼, 로비/조작 버튼, 점수판, 연습 버튼 및 안내 문구 영역은 먹물 메시에서 잘라냄. raycastTarget=false로 입력 통과.
- 매 프레임 메시를 만들지 않고 시작/종료/레이아웃 변경 때만 생성하고 투명도만 갱신.
- 서버 108개 테스트 통과. 확대 판정, 좌우/상하/대각선 발사, 기절 행동 차단, 기존 해금/온라인 동기화 포함.
- Unity 로컬 규칙 검증 통과. PC/모바일 비율의 실제 피격 화면 캡처 및 UI 보호 영역 검사 통과.
- 메시 검증: 화면 3x3의 9개 구역에 분산됨. PC 8905 vertices / 모바일 8371 vertices. 보호된 UI 내부에 삼각형 없음.
- 캡처: Validation/Octopus-Scattered-Ink.png, Validation/Octopus-Scattered-Ink-Mobile.png.
- 최종 디자인 수정: 여러 얼룩 대신 하나의 큰 먹물 덩어리가 약 0.11초 동안 화면에 확 퍼지는 형태로 변경.
- 완전 불투명 유지 및 마지막 0.18초 소멸. UI 보호 유지. 비어 있는 안내 Text의 영역은 제외하여 먹물에 불필요한 가로 빈틈이 생기지 않게 함.
- 최종 PC/모바일 보호 영역 검증: 2630 / 2578 vertices, UI 내부 겹침 없음. 검증용 캡처는 실제 상대 궁극기에 피격된 연습 경기에서 생성.
- 최종 캡처: Validation/Octopus-Large-Ink-PC.png, Validation/Octopus-Large-Ink-Mobile.png.
- 액체 질감 추가: 중앙의 짙은 명암, 가장자리의 짧은 보랏빛 반사광, 천천히 늘어지는 하단 실루엣. 반사광 아래에도 불투명 본체가 있어 경기장이 비치지 않음.
- 최종 액체 버전 PC/모바일 UI 보호 검증 통과: 12218 / 12045 vertices. 피격 시점 실제 화면: Validation/Octopus-Liquid-Ink-PC.png, Validation/Octopus-Liquid-Ink-Mobile.png.
- 최종 배포 버전: 7c3debad-b28a-4be1-b1a6-a85184567f77. 전체 파일 약 17.91 MiB. 최신 HTML 및 4개 빌드 파일, Brotli 인코딩, 계정 API 확인.

## 2026-12-04 먹물 흐름과 UI 경계 보완

- 뾰족한 방사형 돌출을 제거하고 넓은 곡선과 둥글게 맺힌 하단 물방울로 변경. 하단 3곳이 서로 다른 시점부터 수직으로 부드럽게 늘어짐.
- 직사각형 메시 잘라내기를 전용 UI 셰이더로 교체. 조작 버튼/조이스틱은 원형, 점수판/안내는 둥근 사각형 보호 영역을 사용.
- 보호 영역 내부는 먹물이 완전히 사라지고, 바깥쪽 12 UI 단위에만 부드러운 경계 적용. 먹물 본체의 불투명성과 마지막 0.18초 소멸 유지.
- 초기 확장과 흐름 동안 메시 갱신. 내부 링을 8개에서 4개로 줄이고 잘라내기 연산 및 임시 다각형 생성을 제거.
- 실제 상대 궁극기 피격으로 검사. PC 1400x760 / 모바일 비율 844x390에서 각각 35개 UI 내부 픽셀이 먹물 없는 화면과 일치. 터치 차단 없음.
- 캡처 좌표는 렌더링 당시의 화면 크기를 사용하여 검사. 실제 안드로이드 기기의 성능/터치 체감은 별도 확인 필요.
- 캡처: Validation/Octopus-Soft-Ink-PC.png, Validation/Octopus-Soft-Ink-Mobile.png.
- Unity 규칙 검사 및 WebGL 빌드 통과. 배포 버전 d0c40eb7-eaf6-4892-99b1-9f1179075087, 전체 17.91 MiB. 배포 후 최신 HTML/4개 빌드 파일/Brotli/계정 API 정상 확인.

## 2026-12-04 코끼리 추가

- 6번째 캐릭터 코끼리, 상점 해금 750 C. 로비·선수 선택·상점·모션 연습·온라인 카탈로그 연결.
- 코가손: 전방 150 이내 가장 가까운 적 1명을 잡아 들어 올린 뒤 앞으로 던짐. 쿨타임 9초, 기절 1.05초, 구르기 0.55초. 공·아군·궁극기 보호 대상 제외.
- 파멸의 일격: 컷인 후 공중에서 최대 420 거리 조준. 터치/마우스로 지점을 정하고 궁극기/R 재입력. 2초 미입력 시 자동 확정. 하강 중에는 목표 고정.
- 착지 반경 145, 적 밀치기/기절 1.1초 및 공 밀치기. 상대에게도 범위 표시. 상승·하강·회복 중 궁극기 보호.
- 기본/잡기/공중/착지 전용 그림, 곡선 코 모션, 들어 올려지는 대상 높이, 착지 충격파/먼지/효과음/진동, 전용 만화 컷씬.
- 서버 124개 검사 통과: 해금 영속성·중복 차감 방지, 거리/방향/아군/보호 판정, 중단/퇴장/골 이후 포획 해제, 고정 착지 지점, 공중 공 접촉 제외, 2인·4인 컷인 정지 동기화 및 로컬 WebSocket 전달.
- Unity 로컬 판정 및 실제 Play Mode 검사 통과. 6개 로비/상점 선택, 코가손 포즈/들기/던지기, 실시간 컷인, 공중 조준, 착지 모션 및 상대 기절.
- PC 1400x760 / 모바일 비율 844x390 캡처 확인. 실제 Android Chrome 성능과 친구와의 온라인 체감은 별도 확인 필요.
- 에셋·프롬프트·밸런스 기록: Design/Elephant-Art-and-Gameplay.txt. 실제 화면: Validation/Elephant-*.png.
- WebGL 빌드 성공. 배포 f34b5cb2-4f0c-4e95-abb4-1d2688d92548. 전체 18.37 MiB로 이전 대비 약 0.46 MiB 증가. 최신 HTML/4개 빌드 파일 HTTP 200, Brotli 및 계정 API 확인.

## 2026-12-04 코끼리 잡기·투척·궁극기 조작 개선

- 코가손 사거리 150→240, 전방 판정 약 139→174도. 잡힌 뒤 1초 동안 방향키/WASD/조이스틱으로 투척 방향 변경, 시간 만료 시 자동 투척.
- 들고 있는 동안 방향 화살표·남은 시간 표시. 공과 아군은 잡지 않으며 기존 차징 유지.
- 투척 속도 1050→1550, 기절 1.3초. 비행 1초 동안 감속을 줄이고 회전 모션 적용. 벽에 도달하면 비행 종료.
- 빠른 비행 경로를 연속 충돌 검사하여 대상별 1회: 공 속도 1450/코끼리 마지막 터치 기록, 다른 적 속도 1100/기절 0.75초. 아군·궁극기 보호·공중/포획된 공 제외.
- 궁극기 조준 사거리 제한 해제. 경기장 전역을 방향키/WASD/조이스틱으로 초당 650 이동. 조준 시간 4초, 재입력 R/궁극기로 확정, 미입력 시 자동 착지.
- 코끼리 조준은 마우스/터치 위치 입력을 무시. 조준점 이동은 서버/로컬 시뮬레이션에서 동일하게 계산. 하강 중 목표 고정 및 궁극기 보호 유지.
- 서버 130개 검사 통과: 방향 전환·1초 홀드·확대 판정·연쇄 충돌·빠른 비행의 경계 접촉·아군/면역·전체 맵 키보드 조준·기존 멀티플레이 회귀.
- Unity 규칙 검사와 실제 Play Mode 잡기/방향 전환/투척/공중 조준/착지 검사 통과. Validation/Elephant-Rework-Hold.png, Elephant-Rework-Throw.png, Elephant-Rework-Aim.png.
- 실제 Android Chrome 및 친구와의 새 조작감 체감 테스트는 별도 필요.
- WebGL 빌드·배포 완료: 4eab3e50-7804-403e-aafb-a46a47b80a45. 전체 18.38 MiB. 최신 HTML/4개 빌드 파일 HTTP 200, Brotli 및 계정 API 정상 확인.

## 2026-12-04 코끼리 크기·투척 밸런스 조정

- 경기 중 코끼리 몸체 크기를 82%로 축소. 코의 시작 위치와 두께도 같은 비율 적용.
- 투척 초기 속도 1550→1250(약 19% 감소). 서버와 Unity 로컬 규칙 모두 반영.
- 잡기 범위, 1초 방향 선택, 연쇄 충돌, 궁극기 조작 유지.
- 서버 130개 검사 및 Unity 규칙/실제 Play Mode 검증 통과.
- 캡처: Validation/Elephant-Balanced-Hold.png, Validation/Elephant-Balanced-Throw.png.
- WebGL 빌드·배포 완료: 8c5cc0f3-b539-4baa-9001-13086d67b006. 전체 18.38 MiB. 최신 HTML/4개 빌드 파일 및 계정 API 확인.

## 2026-12-04 아기 코끼리 그림체·모션 및 컷씬 통일

- 기본/잡기/공중/착지 그림을 작은 눈, 짧은 다리, 네 발로 선 통통한 아기 코끼리로 교체. 로비/상점/스킬 아이콘도 같은 스프라이트 적용.
- 몸 들썩임은 이동 속도에 부드럽게 연결. 귀·코가 뒤따르는 작은 흔들림 추가. 잡기 때 네 발을 디디고 버티며 던진 후 몸 반동, 착지 눌림 적용.
- 범위·투척 거리·기절 등 서버 판정 변화 없음. 이전 82% 크기 유지.
- 염소/펭귄/토끼/기린/문어 컷씬 그래픽 비교 후 코끼리 선 두께·명암·여백 보완. 아기 모습 유지하며 앞발 내려찍기 포즈로 통일.
- Unity 실제 Play Mode 검증 통과: 셰이더 지원, 이동 변형, 정지 동기화 시각 효과, 잡기/던지기/공중 조준/착지 및 로비/상점.
- PC 1400x760 / 모바일 비율 844x390 컷씬 확인. 실물 Android 성능·터치 체감은 별도 확인 필요.
- 실제 화면: Validation/Elephant-Baby-Run.png, Elephant-Baby-Hold.png, Elephant-Baby-Cutin-PC.png, Elephant-Baby-Cutin-Mobile.png.
- WebGL 배포 완료: 5b79126c-4e0e-4f88-a058-fbfd9a4b1ea9. 전체 18.25 MiB (이전 18.38 MiB). 최신 HTML/4개 빌드 파일 및 계정 API 정상 확인.

## 2026-12-04 코가손 판정 및 투척 거리 추가 축소

- 잡기 거리240→180(25% 축소), 전방 각도 약174→120도. 경기 중 범위 표시도 동일하게 축소.
- 잡힌 상대 투척 속도1250→625. 장애물 없는 투척 이동 변위가 이전의50%인 것을 비교 검사. 벽/다른 충돌이 있으면 실제 도달 지점은 달라짐.
- 홀드1초, 방향 선택, 기절시간, 연쇄 충돌 및 궁극기 유지.
- 서버131개 검사 통과. 새 범위 밖/측면 상대 제외, 전방 대각선 잡기, 짧아진 비행 중 공·적 연쇄 충돌 포함.
- Unity 규칙 및 실제 Play Mode 잡기·투척·모션·궁극기 검사 통과.
- WebGL 및 서버 배포 완료: 5b4eee06-3594-493f-8754-ce4193ee6afd. 전체18.25 MiB. 최신 HTML/4개 빌드 파일 및 계정 API 정상 확인.

## 2026-12-04 코끼리 궁극기 엉덩이 내려찍기 연출

- 공중/착지 그림과 컷씬을 발을 든 앉은 자세로 변경. 엉덩이가 먼저 바닥에 닿도록 구현.
- 공중 자세 회전, 낙하 늘어남, 착지 압축과 작은 반동. 컷씬 등장도 위에서 내려와 눌리는 연출.
- 낙하 속도선, .11초 착지 섬광, 빠른 충격파와 늦게 퍼지는 두 번째 충격파, 먼지20개. 모든 효과 객체 재사용.
- 낙하 효과음 추가, 착지 화면 흔들림 및130ms 진동 요청 강화. 실제 진동 여부는 기기/브라우저 지원에 따름.
- 궁극기 범위/판정/시간/기절/서버 규칙 변화 없음.
- Unity 규칙 및 실제 Play Mode 검증 통과: 이동/정지/잡기/던지기/공중 조준/앉은 하강/착지 포즈/피격 기절/초기 섬광. PC와 모바일 비율 컷씬·착지 캡처 확인.
- 캡처: Validation/Elephant-Butt-Drop.png, Elephant-Butt-Slam.png, Elephant-Butt-Slam-Mobile.png, Elephant-Butt-Cutin-PC.png, Elephant-Butt-Cutin-Mobile.png.
- 실물 Android 진동/성능 체감은 별도 확인 필요.
- WebGL 배포 완료: b82bf11d-2c1b-422f-8a57-549cea59d29b. 전체18.24 MiB. 최신 HTML/4개 빌드 파일 및 계정 API 정상 확인.

## 2026-12-04 거북이 캐릭터

- 상점에서 900 C로 해금. 연습 모드에서도 체험 가능.
- 숨기: 2초 동안 껍질로 숨고 커져 접촉한 적/공을 밀침. 쿨타임 9초.
- 껍질발사: 4초 동안 벽에 반사되는 껍질. 적은 밀려나며 0.5초 기절, 공도 튕김. 아군 제외.
- 껍질 없는 동안 이동 가능, 숨기 불가. 종료 시 껍질이 돌아와 재착용.
- 전용 4포즈와 초록/금색 만화 컷씬, 준비/발사/회전/잔상/복귀 모션 추가.
- 서버 전체 146개 검사 및 Unity 실제 Play Mode 검증 통과. 2인/4인 컷씬 정지 동기화 포함.
- Validation/Turtle-Cutin-Mobile.png, Turtle-Shell-Flight.png, Turtle-Hide.png, Turtle-Shop.png 참고.
- 실물 Android Chrome에서 숨기 접촉, 껍질 반사, 4초 후 복귀, 진동과 프레임 체감 확인 필요.
- WebGL 및 서버 배포 완료: 83cba739-bab6-4c9a-a458-82f72d5e084c. 전체18.54 MiB. 최신 HTML/4개 빌드 파일/압축 및 계정 API 정상 확인.

## 2026-12-04 거북이 난장판 강화

- 숨기 쿨타임 9초 → 4초. 사용 시 이동 입력 방향으로 속도300의 짧은 관성을 남기고 자연 감속. 정지 상태에서는 제자리 숨기. 숨은 뒤 방향 입력으로 궤도를 변경할 수 없음.
- 껍질발사 반경48 → 72, 속도760 → 1800. 발사 방향의 축 성분 최소0.32로 대각선 경로 확보. 4초 지속 유지.
- 커진 반경만큼 벽 반사 경계 조정. 실제 속도에 따른 12단위 이하 세부 이동 판정으로 고속 통과 누락 방지.
- 지면에 기울어진 껍질 회전(초당1600도), 확대된 금빛 잔상. 복귀 크기도 조정.
- 서버 148개 검사 통과. 짧은 관성과 재사용, 확대 판정, 고속 연속 반사 추가 검증. Unity 규칙/실제 Play Mode 통과.
- 배포 완료: d13f358d-793f-4ce8-b5fa-53af0c7578e4. 전체18.54 MiB. 배포된 HTML/게임 파일/압축/계정 API 검사 통과.

## 2026-12-04 껍질 충돌 타격감 및 숨기 해제

- 숨기 중 스킬 재입력으로 즉시 해제. 관성/보호 해제, 기존 쿨타임 유지. 버튼에 숨기 해제 표시.
- 궁극기 피격 구르기0.4초 → 0.85초, 기절0.5초 → 0.95초. 기존 밀치기 속도와 재피격 제한 유지.
- 적/공/벽 충돌음 구분, 강화된 저음 충격과 날카로운 반사음. 동시 소리 재생 간격 제한.
- 충돌 섬광, 확장 충격파, 금빛 파편. 8세트 고정 풀 재사용. 벽 이펙트는 벽 접점에 배치.
- 공격자 및 근접한 피격자의 진동 요청, 상대 타격 시 더 강한 짧은 화면 흔들림.
- 서버150개 검사 및 Unity 실제 Play Mode 검증 통과. 숨기 해제 시 쿨타임/보호, 긴 구르기, 공/적 효과 구분 포함.
- Validation/Turtle-Impact.png 참고. 실제 휴대폰 소리/진동 체감은 별도 확인 필요.
- 배포 완료: 22c0dd58-3413-4206-a16d-80d604a4a498. 전체18.55 MiB. 최신 HTML/게임 파일/압축/계정 API 검사 통과. 경기 전환 시 충돌 풀 초기화 포함.

## 2026-12-04 티라노 포식·포효

- 여덟 번째 동물 티라노 추가. 상점1050 C, 연습 모드에서 체험 가능.
- 포식 쿨타임8초. 짧게 돌진해 적 한 명을 삼킨 뒤 최대1초 제자리 조준. 방향키/조이스틱으로 방향 변경, 스킬 재입력 또는 시간 만료로 뱉기.
- 삼킨 상대와 이름/기절 별을 숨기고, 뱉으면 복구. 티라노 중단·퇴장·골 시 안전 해제. 뱉은 상대의 연쇄 충돌은 없음.
- 포효 반경480. 가까울수록 밀치기/기절 강화. 기존300에서 반경1.6배, 면적2.56배로 확대. 공도 밀치고 아군은 제외.
- 통통한 살구색 아기 티라노 4포즈. 포식 팽창/반동, 포효 준비/가슴 펴기, 원형 충격파3개와 전용 효과음. 기존 캐릭터와 같은 만화식 컷씬.
- 서버 전체165개 검사 통과. 수동/자동 뱉기, 거리별 포효, 확대 범위, 2인/4인 컷씬 동기화 및 해금 저장 포함.
- 실제 Android Chrome의 조작감·진동·프레임 체감은 별도 확인 필요.
- 수정한 그림체와 확대 포효로 Unity 규칙 및 실제 Play Mode 재검증 통과. 로비/상점/포식/뱉기/포효와 PC·모바일 컷씬 캡처 확인. Validation/Trex-Cutin-Mobile.png, Trex-Swallow.png, Trex-Roar.png 참고.
- 배포 완료: a1e22845-8a35-4df6-ae14-cffc93befb53. 전체19.70 MiB. 최신 HTML/게임 파일/압축/계정 API 검사 통과.

## 2026-12-04 티라노 포식 거리·근접 포효 강화

- 포식 뱉기 속도950→1140. 감속/기절/구르기 시간 유지, 벽 없는 동일 조건의 실제 비행거리20% 증가 검사 통과.
- 포효 상대 밀치기350+1450*(1-거리/480), 기절0.25+1.55*(1-거리/480). 근접 최대힘1800/기절1.8초, 가장자리350/0.25초.
- 포효 반경480 유지. 공 밀치기 수치 유지.
- 서버 전체167개 검사 통과. 거리별 위력 단조 감소와 실제 이동거리 비교 포함.
- Unity 규칙 검사 및 웹 빌드 통과. 배포 완료: 14aa6e11-abb4-41f2-9bec-94e569533418. 전체19.70 MiB. 배포 직후 이전 HTML 응답은 재확인에서 해소, 최신 HTML/게임 파일/압축/계정 API 정상 확인.

## 2026-12-04 신규 동물 사운드 연결

- 문어 촉수 → 촉수 당기기, 문어 먹물뿜기 → 먹물 궁극기.
- 파멸의 일격 준비 → 코끼리 공중 조준 시작, 파멸의 일격 내려찍기 → 착지 충격.
- 숨기 후 피격 → 거북이 접촉 타격, 껍질발사 반복 → 발사된 껍질이 존재하는 동안 반복.
- 티라노 포식 & 뱉기 → 삼키기 및 뱉기(하나의 음원 공유), 티라노 포효 → 포효 타격.
- 회전음 전용 AudioSource.loop 사용. 궁극기 컷씬 중 일시정지/재개, 껍질 복귀/골/경기 종료/화면 이탈/컴포넌트 비활성화 시 정지.
- 여러 껍질은 한 회전음을 공유, 마지막 껍질 종료 때 정지. 로딩 완료 전에는 루프를 시작하지 않음.
- 새 음원도 StreamingAssets에서 별도 비동기 로딩, 초기 WebGL data 묶음에 추가하지 않음.
- Unity Play Mode 검증 통과: 28개 MP3 디코딩/재생, 로비·상점·경기 음악 전환, 껍질 회전음 시작·반복·정지·컷씬 일시정지/재개·다중 껍질·골·종료·비활성화 검사.
- 배포 완료: 7203043a-4ac7-4543-aa93-303bc613e4c9. 전체20.13 MiB. 최신 게임 파일/계정 API 정상, 새 음원8개 HTTP200 및 원본 바이트 일치 검사 통과.

## 2026-12-04 원숭이 투척·바나나발사

- 아홉 번째 동물 원숭이, 상점 1200 C. 연습 모드에서 체험 가능.
- 투척 쿨타임 5초. 전방으로 껍질을 던져 상대/공을 밀치고 착지한 곳에 함정 설치.
- 함정은 0.3초 후 활성화, 7초 유지, 1회 발동 후 소멸. 상대는 0.5초 미끄러짐/기절, 공은 밀쳐짐. 자신과 아군 제외.
- 궁극기는 경기장 12개 구역에 바나나를 무작위 설치. 착지 예고 표시, 비행/회전, 바닥 그림자와 팀 색상 링. 소유자당 최대 16개.
- 투척 준비/반동/연속 발사 포즈와 기존 공통 만화식 컷씬. 전용 합성 효과음, 반복 생성 없는 재사용 효과.
- 서버 182개 검사 통과. Unity 규칙 및 실제 Play Mode 검증 통과: 로비/상점, 직격 후 설치, 함정/미끄러짐, 12개 배치/만료, PC·모바일 크기 컷씬.
- Validation/Monkey-Cutin-Mobile.png 및 Monkey-Field-Mobile.png 참고. 실제 Android Chrome 조작감/진동 및 친구와의 플레이 체감은 별도 확인 필요.
- 배포 완료: c89a2914-51d8-4a7c-b484-bcdac3189fe2. 전체 20.55 MiB. 최신 HTML/게임 파일 4개/압축/계정 API 검사 통과.

## 2026-12-04 원숭이 체형·그림체·모션 개선

- 짧은 다리와 둥근 몸통, 살짝 웅크린 자세, 작은 미소로 변경. 기존 동물과 어울리도록 명암과 외곽선 정리.
- 6포즈 시트: 대기/투척 준비/투척 마무리/궁극기/달리기 착지/달리기 도약. 포즈별 발 기준점 정렬.
- 속도에 맞춘 짧은 도약과 팔·발·꼬리 자세 교대, 투척 반동과 착지 움직임을 부드럽게 연결.
- 경기 시간 기준 애니메이션으로 컷씬 중 정지, 프레임당 중복 렌더 시 모션이 이중 진행하지 않음.
- 새 체형과 얼굴로 궁극기 컷씬도 교체. 시트 임포트 최대 1024 유지.
- Unity 규칙 및 실제 Play Mode 검사 통과. 추가 모션 검사: 6포즈 참조, 달리기 두 자세 교대, 정지 후 대기 복귀, 컷씬 중 자세/위치/회전 유지.
- 로비/상점/경기장/PC·모바일 크기 컷씬 확인. Validation/Monkey-Run-Up.png, Monkey-Shop.png, Monkey-Cutin-Mobile.png 참고.
- 실제 Android 기기에서의 조작감은 별도 체험 필요.
- 배포 완료: 95bfb5f7-e8ba-4d75-8736-e74730e82041. 전체 21.46 MiB. 최신 HTML/게임 파일 4개/압축/계정 API 정상 확인.

## 2026-12-04 여우 잔상·환영의 공

- 열 번째 캐릭터 여우 추가, 상점 1350 C 및 연습 모드 체험.
- 잔상: 쿨타임 7초, 전방 물리 분신 0.6초/속도850. 상대 기절·구르기0.65초/밀치기780, 공 밀치기1000. 같은 대상 중복 타격 방지, 아군 및 궁극기 보호 제외.
- 본체 투명화 1.2초, 이동 가능/피격 가능. 본인·아군에게는 반투명, 상대에게는 본체·발밑 링·닉네임·차징 표시·새 발 먼지 숨김.
- 환영의 공: 공통 컷씬 뒤 0.75초 동안 공3개가 섞임. 진짜 공1개+가짜2개, 최대6초. 동일 그림/크기/회전/그림자, 본인과 아군에게만 진짜 공 초록 링.
- 가짜 공은 벽에 반사하며 득점하지 않음. 적 접촉 시 소멸/폭발, 반경90 밀치기850/기절0.65초, 아군 및 궁극기 보호 제외. 공이 들리거나 공중에 있을 때는 궁극기 사용 제한.
- 중복 궁극기는 기존 가짜 공을 교체, 골/재시작/만료/소유자 이탈 시 정리. 서버가 무작위 배치와 판정을 결정.
- 신규 4포즈와 만화식 컷씬, 전용 합성 효과음 및 재사용 이펙트.
- 서버 전체197개 검사 통과: 잔상/투명화/공/아군/보호/만료/벽/정리/해금 저장, 2인·4인 컷씬 동기화 및 실제 WebSocket 검증 포함.
- Unity 규칙 및 Play Mode 검증 통과: 상점/로비, 투명화 양쪽 시점, 공 섞기, 본인/아군/상대/배틀로얄 진짜 공 표시, 폭발과 만료. 실제 친구와 Android 기기 체감은 별도 확인 필요.
- 시각적 속임수이며 네트워크 내용을 분석하는 변조 클라이언트에 대한 정보 차단은 별도 범위.
- 배포 완료: 437b3170-b479-44ae-b44d-9f7642f69666. 전체 21.82 MiB. 최신 HTML/게임 파일4개/압축/계정 API 정상 확인.

## 2026-12-04 고양이 사냥·냥냥펀치

- 열한 번째 동물 고양이 추가. 상점1500 C, 연습 모드 체험 가능.
- 사냥: 범위260 안 가장 가까운 상대 자동 선택, 방향 무관/아군 제외. 대상 없으면 쿨타임 소비 없음. 짧은 도약 후 상대0.6초 제자리 기절, 쿨타임8초.
- 냥냥펀치: 제자리에서 전방 고정 연타15발/1.5초 후 큰 마무리 펀치. 연타 명중은0.18초 기절 갱신/이동력 제거, 빗나가면 기절 해제. 마지막 타격은 강한 밀치기와0.85초 기절·구르기.
- 공은 일반650/마지막1300 힘으로 쳐냄. 기존 궁극기 보호 및 차징 유지 규칙 보존.
- 6포즈, 전용 발바닥 투사체와 잔광, 작은 연타/큰 마무리 효과 구분, 공통 만화식 컷씬·합성 효과음.
- 발바닥16개/잔광16개와 타격 이펙트 재사용. 시트·컷씬 최대1024, 발바닥 최대256 임포트.
- 서버213개 검사 통과. Unity 규칙/Play Mode 검증: 11명 로비·상점, 뒤쪽 적 자동 사냥, 제자리 속박, PC·모바일 컷씬, 연타와 마무리 구르기, 만료, 날아오는 공 수비.
- Validation/Cat-Cutin-Mobile.png, Cat-Punch-Mobile.png, Cat-Finisher-Hit.png 참고. 실제 Android 기기와 친구 플레이 체감은 별도 확인 필요.

### 고양이 다중 직선 연타 개선
- 정면과 좌우 오프셋 다섯 줄에서 0.05초 간격으로 총30발 발사. 각 투사체는 평행한 직선, 마지막 큰 앞발은 중앙.
- 양 앞발 모션 속도 증가,16개 투사체/잔광 풀. 실제 타격 판정도 줄별로 적용.
- 서버214개 검사 및 Unity 규칙·실제 Play Mode 검증 통과.
- 배포 완료: 7933d849-ac08-4e43-974a-d2d198553a21. 패키지23.19 MiB(전체 파일 합계). 최신 HTML·4개 빌드 파일·압축·계정 API 응답 확인. 실제 휴대폰 체감은 별도 확인 필요.

### 고양이 피격 타격감·이동 조준
- 냥냥펀치 중 이동40 units/s(기본 달리기220의 약18%). 조이스틱/방향키로 이동하며 이후 발사 방향 전환, 입력 해제 시 멈추고 방향 유지.
- 이전 발사체는 원래 직선 궤도 유지. 대각선 속도 제한. 마지막 강타도 현재 바라보는 방향.
- 실제 피격 시 그림만 짧게 뒤틀림/찌그러짐, 접촉 섬광 위치 분산,3종 연타음 교차. 물리 위치 고정·탈출·궁극기 보호 유지.
- 공격자/피격자에게 약한 화면 흔들림과 간격 제한 진동, 마지막 강타는 더 강하게. 게임 전체 히트스톱 없음.
- 서버216개 검사 통과, Unity 규칙 및 Play Mode 통과. 실제 Android 진동·체감은 별도 확인.
- 배포 e9f967e0-f499-4dc0-a9f0-312703671477,23.20 MiB. 최신 HTML/게임 파일4개/압축/계정 API 검증 통과.

## 유니콘 (12번째 선수)
- 상점1650 C, 연습 모드에서도 선택 가능. 별회오리 쿨타임9초: 전방 회오리가 상대/공을0.7초 붙잡았다 무작위 방향으로 사출. 궁극기 보호·아군·들린 공 제외.
- 무지개길6초: 자신/아군 이동1.25배, 일반 스킬 쿨타임 회복1.5배, 박치기 힘1.2배. 길을 벗어나면 해제, 중첩 안 됨, 배틀로얄 본인만 적용.
- 모든 무작위 사출은 서버 판정으로 공유. 포획 중 차징 보존, 이탈·득점 정리, 경기장 경계 보정. 온라인 이동 예측도 강화 속도 반영.
- 여섯 포즈와 뿔 시전/앞발 내려찍기, 회전 별과 나선, 바닥 무지개/강화 링, 공통 만화식 컷씬, 합성 효과음 추가.
- 서버232개 검사(스킬9, 궁극기2/4인 동기화6, 해금 지속1 추가) 통과. Unity 규칙·Play Mode 통과, PC/모바일 비율 스크린샷 확인.
- Validation/Unicorn-Star-Capture.png, Unicorn-Rainbow.png, Unicorn-Cutin-Mobile.png, Unicorn-Shop.png 참고.
- 실제 Android Chrome의 터치/진동 체감 및 친구와 밸런스 플레이는 별도 확인 필요.

### 무지개길 확장
- 고정 길이 대신 시전 방향의 경기장 끝까지 생성. 가로·세로·대각선 경계 계산, 폭190→300(약1.58배), 시전자 뒤쪽100까지 포함.
- 확장된 길 전체에 동일한 아군 강화 적용. 서버233개 검사 통과.
- 확장 버전 배포 완료: c27603b4-438b-4f70-aa6a-5367908c1fe8. 패키지24.38 MiB. 최신 HTML·4개 게임 파일·압축·계정 API 응답 검증 통과.

### 유니콘 아기 비율 통일
- 목을 거의 드러나지 않게 짧게 하고 몸통·얼굴을 둥글게, 다리를 짧고 굵게 수정. 작은 뿔·짧은 주둥이·작은 파스텔 갈기와 꼬리로 단순화.
- 여섯 모션 이미지와 궁극기 컷씬, 상점/로비 초상화 전체 교체.
- 기존1024 텍스처 제한 유지. Unity 규칙·Play Mode 통과, 상점12마리 비교/별회오리/모바일 컷씬 시각 확인.
- Validation/Unicorn-Baby-Shop.png, Unicorn-Baby-Cutin-Mobile.png 참고.
- 아기 외형 버전 배포:06642b10-7c38-479b-b600-1e4d2088167a. 전체24.15 MiB(이전보다 약0.23 MiB 감소), 최신 HTML/4개 빌드 파일/압축/계정 API 검증 통과.

### 유니콘 양방향 무지개길과 별 유성
- 별회오리 크기·포획 범위20% 확대, 회전 선과 별 밝기 강화.
- 시전자 위치에서 전후 경기장 끝까지0.25초 동안 길이 펼쳐짐.
- 길 지속 중0.6초 간격으로 별 유성 생성,0.55초 착지 예고 후 상대와 공을 밀침. 아군 제외, 서버에서 무작위 위치 결정.
- 서버238개 검사 및 Unity 규칙/Play Mode 통과. PC·모바일 비율 이미지 확인. 실제 Android 터치와 친구 멀티 체감은 별도 확인 필요.
- Validation/Unicorn-Meteors.png, Unicorn-Meteors-Mobile.png 참고.
- 유성 버전 배포:65f2bdb8-9e26-45d1-812e-435ce6bb784c. 패키지24.14 MiB, 최신 HTML·4개 빌드 파일·압축·계정 API 검증 통과.

### 가로 무지개길·빠른 유성
- 시전 방향과 무관하게 시전자 높이에서 경기장 좌우 끝까지 가로 길 생성.
- 유성 간격0.6→0.3초, 낙하0.55→0.32초. 착지 폭발1.5배, 별/잔상 확대, 충격음 강화, 근처 착지 시 약한 화면 흔들림.
- 밀쳐내는 힘은 유지. 서버238개 검사 통과. 실제 휴대폰 체감 확인 필요.
- Unity 규칙·실행·웹 빌드 통과, 착지 화면 확인. 배포130c9ef5-dcad-4eec-9e52-0332148b43e4,24.14 MiB. 실제 주소 최신 파일/압축/API 확인 완료.

### 경기장 전체 무지개
- 무지개가 경기장 바닥 전체를 채우며 아군 강화와 무작위 유성 범위도 전체 경기장으로 확대.
- 유성에 맞은 상대는 밀려나면서0.8초 기절. 공은 밀려남. 궁극기 보호와 차징 보존 유지.
- 서버238개 검사 통과.

### 최종: 넓은 길과 구름
- 전체 경기장 버전은 배포하지 않음. 사용자 수정에 따라 길 폭300→450으로 변경.
- 좌우 끝 구름 연출, 길 위에만 강화와 유성 적용. 유성0.8초 기절 유지.
- 서버238개 및 Unity 실행 검사 통과.
- 최종 구름길 배포:a7a01443-b438-489d-bd4e-da536c8413be.24.14 MiB, 빌드·최신 파일·압축·계정 API 확인 완료. 실제 휴대폰/친구 플레이 체감 확인 필요.

### 유성 꼬리·명중 연출
- 끝이 가늘어지는3겹 불꽃 꼬리, 착지 별 섬광/별 파편 추가.
- 실제 상대/공 명중을 서버에서 구분해 더 강한 폭발·소리·시전자 진동 적용. 바닥 충돌은 약하게.
-239개 서버 검사 및 Unity 실행 통과. 실제 Android 진동/소리 체감 확인 필요.
- 유성 연출 빌드/배포:a91d937d-4aae-4051-8e8c-f69626c66273,24.15 MiB. 실기기 진동/음향 체감 확인 필요.
- 배포 전파 후 최신 HTML·4개 파일·압축·계정 API 확인 완료.

### 루돌프·13번째 캐릭터
- 트리 소환: 전방190, 낙하 예고0.5초, 착지 시 상대0.7초 기절/밀침, 공 밀침. 트리3초간 적/공 차단, 아군 통과.
- 산타:4초간850 속도 자동 전진, 느린 조향/벽 반사, 접촉0.8초 기절. 2대2 아군 거리 무관 강제 동승/조작 잠금, 종료·골·접속 종료 때 해제.
- 상점1800코인. 새 외형6포즈/산타 컷씬/눈가루/방울 효과음.
- 서버255개 검사 및 Unity 규칙·실행 검증 통과. 실제 Android/친구 체감 확인 필요.
- 루돌프 최종 배포:c79834d3-ddbd-44a2-9daa-e2883375c68b. 웹 패키지26.11 MiB(약1.96 MiB 증가). 최신 HTML·4개 파일·압축·계정 API 검증 완료. Validation/Rudolph-Sleigh.png, Rudolph-Cutin-Mobile.png 참고.

### 아군이 앞에서 끄는 썰매
- 축소 좌석 탑승을 제거. 아군은 원래 크기와 달리기 모습으로 진행 방향 앞에 배치, 두 줄의 끈 연결.
- 종료까지 함께 이동/조작 잠금 유지. 방향전환·벽 근처 위치·종료 해제 검사 통과.
- 아군 견인 버전 배포:ad5060c1-302c-4f36-82af-78712b4e969b.26.13 MiB. Unity 실행/빌드 및 최신 파일/압축/API 검사 통과. Validation/Rudolph-Pulling.png 참고.

Rudolph baby art/audio release 2026-12-04: 91129e8b-5711-43c3-bb3a-25d890578a54. Unity PC/mobile-sized visual captures and35-clip decode/loop lifecycle passed. Live assets and7 new audio hashes verified. Android Chrome physical volume balance and touch playtest pending.
