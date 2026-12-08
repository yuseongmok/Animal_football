# 와일드 킥 — 모의 결제

실제 결제는 하지 않는다. 수업 DummyIAP의 상품/상태 모델을 기존 Cloudflare 로그인과 서버 재화 구조에 맞게 구현했다. 원본 DummyIAP의 Firebase 클라이언트 지갑은 사용하지 않는다.

## 상품
- coin_120: 모의 600원, 120코인.
- coin_300: 모의 1,200원, 300코인. 기존 300코인 동물 뽑기에 사용.
- coin_600: 모의 2,200원, 600코인.
- coin_1000: 모의 3,300원, 1,000코인.
- club_supporter: 모의 3,300원, 계정당 1회. 로비 금색 닉네임 표시 및 구단 배지. 능력치 변화 없음.
- starter_pack: 모의 1,800원, 300코인과 동물 뽑기권 1장. 기존·신규 계정 모두 계정당 1회.
- nickname_ticket: 모의 600원, 닉네임 변경권 1장. 반복 구매 가능. 이름 저장 성공 시에만 1장 차감.
- 확인창의 테스트 버튼으로 정상 / 대기 후 완료 / 실패를 선택. 취소 버튼은 Cancelled.

## 구단 매점 UI
크림색 상품 카드, 민트 줄무늬 차양, 금색 가격 버튼을 사용한다. 코인 / 패키지 / 아이템 탭으로 구분하며 코인 잔액을 누르면 코인 탭으로 진입한다. 로비 프로필을 누르면 닉네임 변경 화면을 연다. 상품 그림은 기존 동물 스프라이트와 재사용 UI 도형으로 구성해 대형 추가 이미지 다운로드를 피했다.
닉네임 변경은 서버에서 2~10자 한글·문자·숫자·밑줄을 검증하며 현재 이름과 동일하면 차감하지 않는다. 변경 요청 ID와 이름·차감 결과를 같은 사용자 레코드에 저장해 재전송 시 중복 차감을 방지한다.

## 저장과 복구
Cloudflare의 user 레코드가 코인과 보유 권한의 유일한 기준이다. 구매 요청 ID와 지급 내역을 같은 user 레코드에 저장한다. 같은 ID 재요청은 재지급하지 않는다.
Firebase `/purchases/{gameAccountId}/{transactionId}`에 모의 구매를 먼저 기록한 후 지급한다. 이후 Success를 기록한다. 두 서비스 사이에 분산 트랜잭션은 없으므로 Firebase에 Pending이 잠시 남을 수 있다. Cloudflare outbox와 Durable Object alarm이 최종 기록을 재시도한다.
연결 실패 시 Pending으로 유지하고 보상은 지급하지 않는다. 계정별 대기 결제 1개, 체험 주문 최대 500개. 새로고침·재접속 후 상점을 열어 대기 건을 복구한다.

## Firebase 설정 — 실제 연결 및 검증 완료 (2026-12-08)
DB URL: https://wild-kick-default-rtdb.firebaseio.com
Cloudflare vars에 FIREBASE_DATABASE_URL 설정됨.
Cloudflare secret `FIREBASE_SERVICE_ACCOUNT`에 승인된 프로젝트 서비스 계정 JSON을 등록했다. Git, Unity Assets, 브라우저 코드, 채팅에 키를 넣지 않는다.
서비스 계정 OAuth REST 접근을 사용하므로 Firebase 로그인으로 게임 계정을 교체할 필요가 없다. Firebase UID가 아닌 기존 게임 계정 ID를 기록 키로 사용한다.
이 경로는 서버에서만 쓰므로 수업용 `auth.uid` 클라이언트 쓰기 규칙을 새로 개방하지 않는다. 기존 다른 데이터 규칙은 덮어쓰지 않는다. 구매 경로의 일반 클라이언트 read/write는 차단한다. 상위 경로의 공개 허용 규칙이 없는지도 확인한다.

공식 참고:
- https://firebase.google.com/docs/database/rest/auth
- https://firebase.google.com/docs/database/rest/save-data

## 제출 확인
1. 실제 Firebase 인증 연결 후 테스트 계정으로 코인/서포터 각각 구매.
2. Firebase purchases 아래 product, transactionId, time, mode=simulation, state=Success 캡처.
3. 코인으로 동물 뽑기, 서포터 재구매 차단, 재로그인 복원 확인.
4. 취소/실패/대기 테스트 및 Cloudflare workers.dev 주소 제출.

## 검증
`node --test web/tests/accounts.test.mjs web/tests/payments.test.mjs web/tests/draw.test.mjs`
Unity `AnimalFootball.Editor.PaymentValidation.Run`: 로컬 HTTP 테스트 서버(8793) 사용. Firebase만 mock이며 실제 Firebase 쓰기를 검증한 것은 아니다.

실제 배포 검증: 코인 지급, 거래 재시도 중복 방지, 서포터 중복 구매 차단, 취소, 실패, 대기 완료, 뽑기 비용 차감, 재로그인 복원 및 Firebase 인증 읽기 검증 통과. 증빙은 Validation/Payment-live.json. 최종 배포 버전 5d616f35-225f-408c-8024-d07ad1d53fd5.

상품 7종 확장 배포 검증(2026-12-08): 코인 4종 정확 지급, 스타트 팩 두 보상 및 중복 방지, 닉네임 검증·1회 차감·재로그인 복원, Firebase 7건 Success 확인. Validation/Store-live.json. 배포 버전 e881d166-e2b5-4255-90ac-0eaa29e7396a. Unity UI 검증은 844×390 및 1400×760 렌더링 기준이며 실제 휴대폰 터치·키보드는 별도 실기 확인이 필요하다.
