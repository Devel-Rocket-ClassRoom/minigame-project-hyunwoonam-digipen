# Firebase Managers — 재사용 가능한 Firebase 접근 레이어

게임 도메인을 모르는 순수 Firebase 인증·Realtime Database 접근 코드다.
이 프로젝트에서 직접 작성했으며, `Assets/Scripts/Firebase/Managers/` 아래에 둔다.
클래스 이름은 기존 학습 예제(FirebaseEx)의 이름을 따랐고, EX 에 없던 추가물은 각 파일 헤더에 `[추가]`로 표시했다.

## 구성

| 파일 | 역할 | EX 대응 |
| --- | --- | --- |
| `FirebaseInitializer` | 초기화 진입점. App/Database/Auth 생성·노출 + 준비 상태. | EX `FirebaseInitializer` |
| `AuthManager` | 인증 매니저. 이메일 가입/로그인, 익명, 로그아웃, 상태 이벤트. | EX `AuthManager` |
| `RealtimeDbService` | DB 접근 매니저(범용 CRUD/리스트/리스너). | [추가] EX 없음 |
| `FirebaseResult` / `FirebaseResult<T>` | 성공/값/에러 결과 타입. | [추가] EX는 튜플 |
| `FirebaseValue` | RTDB 원시값 안전 변환. | EX `FirebaseValue` (+추가 변환) |
| `TimeUtil` | Unix/ISO8601 시간 헬퍼. | EX `TimeUtil` (+NowIso 추가) |
| `FirebaseConfig` | 선택적 설정 ScriptableObject. | EX `FirebaseConfig` (최적화) |

인증 매니저(`AuthManager`)와 DB 매니저(`RealtimeDbService`)가 분리되어 있고,
게임 도메인(닉네임/최고 층 등)은 상위 `Assets/Scripts/Firebase/AccountManager` 가 담당한다.

## 의존성

- **UniTask** (`com.cysharp.unitask`)
- **Firebase SDK** — `Firebase.App` / `Firebase.Auth` / `Firebase.Database`
- `google-services.json` (Assets 루트) — DB URL 등 설정을 SDK 가 자동으로 읽는다.

## 사용법

```csharp
// 방법 A) FirebaseInitializer 를 씬에 두고 매니저 래퍼 사용
bool ready = await FirebaseInitializer.Instance.WaitForInitializationAsync();
AuthManager auth = FirebaseInitializer.Instance.AuthService;   // [추가] 래퍼
RealtimeDbService db = FirebaseInitializer.Instance.DbService; // [추가] 래퍼
var login = await auth.SignInUserWithEmailAsync("a@b.com", "secret123");

// raw 인스턴스가 필요하면(EX 와 동일하게 노출):
//   FirebaseInitializer.Instance.Auth      // FirebaseAuth
//   FirebaseInitializer.Instance.Database  // FirebaseDatabase

// 방법 B) 직접 초기화 후 매니저 생성 (현재 AccountManager 방식)
var status = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();
var app = FirebaseApp.DefaultInstance;
var authService = new AuthManager(FirebaseAuth.GetAuth(app), true);
var dbService = new RealtimeDbService(FirebaseDatabase.GetInstance(app), true);
```

## 다른 프로젝트로 옮길 때

이 `Managers` 폴더를 복사하고, 대상 프로젝트에 UniTask + Firebase SDK + google-services.json 을 두면 된다.
