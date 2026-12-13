# SP-12 원 데이터: 글꼴·글리프·글자 폭

- OS Unix 26.6.2, Avalonia 기본 글꼴 `Helvetica`, 설치 글꼴 수 246

## 글꼴 후보별 글리프 포함 여부 (SkiaSharp 로 해당 글꼴 파일 직접 조회; 설치 안 된 글꼴은 `미설치`)

| 글리프 | Segoe UI | Malgun Gothic | Apple SD Gothic Neo | Noto Sans KR | Helvetica Neue | Arial | Menlo |
|---|---|---|---|---|---|---|---|
| 도(°) U+00B0 | 미설치 | 미설치 | O | 미설치 | O | O | O |
| 곱(×) U+00D7 | 미설치 | 미설치 | O | 미설치 | O | O | O |
| 말줄임(…) U+2026 | 미설치 | 미설치 | O | 미설치 | O | O | O |
| 마이너스(−) U+2212 U+2212 | 미설치 | 미설치 | **X** | 미설치 | O | O | O |
| 제곱(²) U+00B2 | 미설치 | 미설치 | O | 미설치 | O | O | O |
| 가운뎃점(·) U+00B7 | 미설치 | 미설치 | O | 미설치 | O | O | O |
| + U+002B | 미설치 | 미설치 | O | 미설치 | O | O | O |
| ~ U+007E | 미설치 | 미설치 | O | 미설치 | O | O | O |
| = U+003D | 미설치 | 미설치 | O | 미설치 | O | O | O |
| ✓ U+2713 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | O |
| ✕ U+2715 | 미설치 | 미설치 | **X** | 미설치 | **X** | **X** | O |
| ● U+25CF | 미설치 | 미설치 | O | 미설치 | O | O | O |
| ○ U+25CB | 미설치 | 미설치 | O | 미설치 | **X** | O | O |
| ⚠ U+26A0 | 미설치 | 미설치 | **X** | 미설치 | **X** | **X** | O |
| ⓘ U+24D8 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | **X** |
| ⛔ U+26D4 | 미설치 | 미설치 | **X** | 미설치 | **X** | **X** | **X** |
| ◆ U+25C6 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | O |
| ▶ U+25B6 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | O |
| □ U+25A1 | 미설치 | 미설치 | O | 미설치 | **X** | O | O |
| △ U+25B3 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | O |
| → U+2192 | 미설치 | 미설치 | O | 미설치 | **X** | O | O |
| « U+00AB | 미설치 | 미설치 | O | 미설치 | O | O | O |
| 한글 '가' U+AC00 | 미설치 | 미설치 | O | 미설치 | **X** | **X** | **X** |
| Latin 'W' U+0057 | 미설치 | 미설치 | O | 미설치 | O | O | O |

## 제품 문구 사전(641키)에 쓰인 비ASCII·비한글 글자 24종: °·Δ–—…→↔−①②③④⑤⑥ⓘ◆○◌⚠⛔✓❄🔒

- Skia 기본 글꼴 `Helvetica` 이 직접 가진 글자: °·Δ–—…−
- 기본 글꼴에 없어 대체 글꼴이 필요한 글자: →↔①②③④⑤⑥ⓘ◆○◌⚠⛔✓❄🔒
  - U+2192 `→` → 대체 글꼴 Lucida Grande
  - U+2194 `↔` → 대체 글꼴 Apple SD Gothic Neo
  - U+2460 `①` → 대체 글꼴 Apple SD Gothic Neo
  - U+2461 `②` → 대체 글꼴 Apple SD Gothic Neo
  - U+2462 `③` → 대체 글꼴 Apple SD Gothic Neo
  - U+2463 `④` → 대체 글꼴 Apple SD Gothic Neo
  - U+2464 `⑤` → 대체 글꼴 Apple SD Gothic Neo
  - U+2465 `⑥` → 대체 글꼴 Apple SD Gothic Neo
  - U+24D8 `ⓘ` → 대체 글꼴 Apple SD Gothic Neo
  - U+25C6 `◆` → 대체 글꼴 Lucida Grande
  - U+25CB `○` → 대체 글꼴 Lucida Grande
  - U+25CC `◌` → 대체 글꼴 Apple SD Gothic Neo
  - U+26A0 `⚠` → 대체 글꼴 Hiragino Sans
  - U+26D4 `⛔` → 대체 글꼴 Apple Color Emoji
  - U+2713 `✓` → 대체 글꼴 Lucida Grande
  - U+2744 `❄` → 대체 글꼴 Zapf Dingbats
  - U+1F512 `🔒` → 대체 글꼴 Apple Color Emoji

## 줄 높이(DesiredSize.Height, FontSize 14): 언어 전환 때 레이아웃 점프가 생기는지

| FontFamily | 한국어 `도면 열기` | English `Open drawing` | 혼합 `열기 Open` | 기호 `° × … − ²` | 한글+영문+기호 |
|---|---|---|---|---|---|
| (제품 현재: 지정 없음) | 17.00 | 14.00 | 17.00 | 14.00 | 17.00 |
| Segoe UI, Malgun Gothic, Apple SD Gothic Neo, Noto Sans KR | 17.00 | 17.00 | 17.00 | 17.00 | 17.00 |
| Apple SD Gothic Neo | 17.00 | 17.00 | 17.00 | 17.00 | 17.00 |
| Helvetica Neue | 18.00 | 17.00 | 18.00 | 17.00 | 18.00 |
| Arial | 18.00 | 17.00 | 18.00 | 17.00 | 18.00 |

## 평균 글자 폭 (FormattedText, FontSize 14, 제품 기본 글꼴)

- 한글 1자 평균 12.11px (= 0.87em)
- 의사 영어(공백 포함) 1자 평균 6.77px → 한글 대비 0.56배 (글자 수 2.0배면 폭 1.12배, 2.5배면 1.40배)
- 실제 영어 후보 58개 문구(공백 포함) 1자 평균 6.30px → 한글 대비 0.52배
- 실제 영어 후보 대 한국어 **폭 비** (영어 폭 / 한국어 폭, 58개): 중앙값 1.24, 최대 2.38, 최소 0.55, 1.3 초과 24개
- 실제 영어 글자 수 / 한글 글자 수: 중앙값 2.50, 최대 5.50 (diff.kind.Unchanged)
- 폭 비 상위 8개:
  - `menu.compare` 폭 비 2.38, 글자 수 비 3.50
  - `diff.kind.Unchanged` 폭 비 2.31, 글자 수 비 5.50
  - `diff.kind.Deleted` 폭 비 1.98, 글자 수 비 4.50
  - `label.geometryOnly` 폭 비 1.96, 글자 수 비 4.36
  - `diff.kind.Changed` 폭 비 1.90, 글자 수 비 4.50
  - `btn.cancel` 폭 비 1.80, 글자 수 비 3.00
  - `tool.zoomWindow` 폭 비 1.72, 글자 수 비 2.75
  - `status.ready` 폭 비 1.67, 글자 수 비 2.50
