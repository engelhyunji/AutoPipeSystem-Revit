# 3D Pipe Auto-Routing Simulator

SK하이닉스 반도체 설비 시나리오를 가정한 **보이지 않는 배관(3D 공간 경로)** 자동 라우팅 데모입니다.

## 핵심 기능
- 3D 그리드 환경에서 시작/도착 지점 사이의 최소 비용 경로를 A*로 탐색
- 랜덤 장애물(설비/장비) 생성 및 회피
- 비용 함수: 직진/꺾임/장애물 근접 패널티
- 충돌 검사에서
  - **내적(dot product)**: 꺾임 비용(방향 변화) 계산
  - **외적(cross product)**: 세그먼트-장애물 중심선 교차 위험도 보정
- Three.js 기반 인터랙티브 시각화

## 실행
정적 파일만으로 동작합니다.

```bash
python3 -m http.server 8080
```

브라우저에서 `http://localhost:8080` 접속.

## 배포
다음 중 원하는 방식으로 배포할 수 있습니다.
- GitHub Pages
- Netlify
- Vercel (Static)

빌드 단계 없이 `index.html`, `app.js`, `styles.css`를 그대로 배포하면 됩니다.
