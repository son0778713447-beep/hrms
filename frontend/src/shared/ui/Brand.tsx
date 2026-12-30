export function Brand() {
  return <div className="trio-brand" aria-label="TrioFlow HRMS">
    <img src="/trioflow.svg" alt="" width="40" height="40" />
    <strong>TrioFlow</strong><span>HRMS</span>
  </div>;
}

export function FlowLines() {
  return <svg className="trio-lines" aria-hidden="true" viewBox="0 0 480 220" preserveAspectRatio="none" fill="none">
    {Array.from({ length: 32 }, (_, i) => <path key={i} stroke="currentColor" strokeWidth="1" opacity={.12 + i * .012}
      d={`M-5 ${28 + i * 5} C 116 ${240 - i}, 205 ${-81 + i * 8}, 315 ${62 + i * 3} S 448 ${111 + i * 3}, 500 ${-12 + i * 5}`} />)}
  </svg>;
}
