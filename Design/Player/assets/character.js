(function (root, factory) {
  const api = factory();
  if (typeof module === 'object' && module.exports) module.exports = api;
  else root.BeatbladeCharacter = api;
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  const WIDTH = 16;
  const HEIGHT = 16;
  const colors = {
    outline: '#171527', hair: '#30263b', hairLight: '#584355', hairHi: '#826176',
    skin: '#ffd4b8', skinShade: '#e99488', eye: '#25213a', white: '#f3f4ff',
    jacket: '#edf2ff', jacketShade: '#b4c6e5', blue: '#5278c9', blueDeep: '#354a83',
    cyan: '#42efff', cyanDeep: '#1684bb', purple: '#a65af5', purpleLight: '#d39cff',
    pink: '#fa69cf', gold: '#ffe58c', pants: '#24263d', boot: '#17192c', glow: '#54f5ff',
  };
  const animations = {
    idle: { fps: 5, frames: 4, label: '대기' },
    beat: { fps: 8, frames: 4, label: '리듬' },
    walk: { fps: 9, frames: 4, label: '걷기' },
    run: { fps: 14, frames: 4, label: '달리기' },
    vertical: { fps: 9, frames: 4, label: '상하 이동' },
    melee: { fps: 12, frames: 4, label: '근접 공격' },
    ranged: { fps: 9, frames: 4, label: '원거리 공격' },
    skill: { fps: 10, frames: 6, label: '스킬' },
    potion: { fps: 7, frames: 4, label: '포션' },
    hurt: { fps: 9, frames: 3, label: '피격' },
    down: { fps: 7, frames: 3, label: '다운' },
    death: { fps: 6, frames: 4, label: '사망' },
    victory: { fps: 6, frames: 4, label: '승리' },
  };
  const directions = [
    { id: 'down', label: '정면 / 아래', view: 'front' },
    { id: 'up', label: '후면 / 위', view: 'back' },
    { id: 'left', label: '왼쪽', view: 'left' },
    { id: 'right', label: '오른쪽', view: 'right' },
  ];

  function drawSprite(ctx, kind, frame, direction = 'down') {
    const c = colors;
    const rect = (x, y, w, h, color) => { ctx.fillStyle = color; ctx.fillRect(x, y, w, h); };
    const px = (x, y, color) => rect(x, y, 1, 1, color);
    const index = Number(frame) || 0;
    const step = kind === 'walk' || kind === 'run' || kind === 'vertical'
      ? [0, 1, 0, -1][index % 4] : 0;
    const bob = kind === 'idle' ? [0, 0, -1, 0][index % 4]
      : kind === 'beat' ? [0, -1, 0, 1][index % 4]
      : kind === 'run' ? [0, -1, 0, 1][index % 4]
      : kind === 'skill' ? [0, -1, -1, 0, 1, 0][index % 6]
      : 0;
    if (direction === 'left') { ctx.save(); ctx.translate(WIDTH, 0); ctx.scale(-1, 1); }

    if (kind === 'down' || (kind === 'death' && index >= 2)) {
      const settle = kind === 'death' ? Math.min(2, index - 1) : index % 2;
      rect(1, 13, 9, 1, c.outline);
      rect(2, 10 + settle, 5, 4 - settle, c.hair);
      rect(3, 9 + settle, 4, 3, c.hairLight);
      rect(5, 11 + settle, 3, 3 - settle, c.skin);
      rect(7, 11 + settle, 5, 3 - settle, c.jacket);
      rect(8, 12 + settle, 3, 1, c.cyan);
      rect(11, 12 + settle, 3, 2 - settle, c.pants);
      rect(13, 13, 2, 1, c.boot);
      if (kind === 'death' && index === 3) { px(4, 8, c.purpleLight); px(10, 8, c.purple); px(13, 6, c.cyan); }
      if (direction === 'left') ctx.restore();
      return;
    }

    // Rear view: dark tousled hair and the luminous crest on the jacket.
    if (direction === 'up') {
      rect(4, 0 + bob, 8, 2, c.hair);
      rect(2, 1 + bob, 12, 5, c.hairLight);
      rect(3, 2 + bob, 10, 4, c.hair);
      rect(1, 3 + bob, 3, 3, c.hair);
      rect(12, 3 + bob, 3, 3, c.hair);
      rect(2, 2 + bob, 1, 2, c.cyan);
      rect(13, 1 + bob, 1, 1, c.pink);
    } else {
      // Chibi head, messy fringe, and the signature twin-lens goggles.
      rect(4, 3 + bob, 8, 6, c.skin);
      rect(3, 4 + bob, 2, 4, c.skinShade);
      rect(11, 4 + bob, 2, 4, c.skinShade);
      rect(3, 1 + bob, 10, 4, c.hair);
      rect(4, 0 + bob, 8, 3, c.hairLight);
      rect(2, 2 + bob, 2, 4, c.hair);
      rect(12, 2 + bob, 2, 4, c.hair);
      px(2, 3 + bob, c.cyan); px(1, 4 + bob, c.cyanDeep); px(13, 3 + bob, c.hair);
      rect(4, 1 + bob, 4, 2, c.outline); rect(9, 1 + bob, 4, 2, c.outline);
      rect(5, 1 + bob, 2, 2, c.purple); rect(10, 1 + bob, 2, 2, c.purple);
      rect(5, 2 + bob, 2, 1, c.cyan); rect(10, 2 + bob, 2, 1, c.cyan);
      px(5, 2 + bob, c.white); px(10, 2 + bob, c.white);
      rect(7, 1 + bob, 3, 1, c.hair);
      rect(4, 4 + bob, 2, 2, c.hair); rect(7, 4 + bob, 3, 2, c.hairLight);
      rect(5, 6 + bob, 1, 1, c.eye); rect(10, 6 + bob, 1, 1, c.eye);
      px(5, 7 + bob, c.pink); px(11, 7 + bob, c.pink);
      rect(6, 8 + bob, 4, 1, c.skinShade);
      px(5, 4 + bob, c.cyan); px(12, 5 + bob, c.hairHi);
    }

    // Coat, bright shoulder panels, scarf, and dark trousers.
    const runShift = kind === 'run' ? step : kind === 'walk' || kind === 'vertical' ? step : 0;
    const armSwing = kind === 'run' ? [2, -2, -1, 2][index % 4]
      : kind === 'walk' || kind === 'vertical' ? [1, -1, -1, 1][index % 4]
      : kind === 'victory' ? -2 : 0;
    rect(4, 9 + bob, 8, 4, c.jacket);
    rect(3, 9 + bob, 2, 3, c.white); rect(11, 9 + bob, 2, 3, c.white);
    rect(4, 9 + bob, 2, 1, c.purple); rect(10, 9 + bob, 2, 1, c.cyan);
    rect(6, 9 + bob, 4, 4, c.white); rect(7, 10 + bob, 2, 3, c.blue);
    rect(6, 10 + bob, 1, 2, c.jacketShade); rect(9, 10 + bob, 1, 2, c.jacketShade);
    rect(4, 12 + bob, 8, 1, c.blueDeep);
    rect(5, 12 + bob, 2, 1, c.gold); rect(9, 12 + bob, 2, 1, c.pink);
    rect(6 + runShift, 13, 2, 2, c.pants); rect(9 - runShift, 13, 2, 2, c.pants);
    rect(5 + runShift, 15, 3, 1, c.white); rect(9 - runShift, 15, 3, 1, c.white);
    rect(6 + runShift, 15, 2, 1, c.cyan); rect(10 - runShift, 15, 2, 1, c.cyan);
    rect(5, 8 + bob, 6, 1, c.pink); rect(6, 8 + bob, 3, 1, c.cyan);
    // Arms swing in opposite phase while running; potion and weapon poses replace one hand.
    rect(2, 10 + bob - armSwing, 2, 2, c.blue); rect(2, 12 + bob - armSwing, 1, 1, c.skin);
    if (kind === 'potion' && index >= 1 && index <= 2) {
      rect(12, 7, 2, 2, c.purple); px(12, 6, c.white); px(13, 8, c.cyan);
    } else if (kind === 'ranged') {
      rect(12, 10 + bob, 2, 1, c.skin); rect(13, 9 + bob, 2, 1, c.blue);
      rect(14, 9 + bob, 2, 1, c.cyan); if (index >= 2) px(15, 9 + bob, c.white);
    } else {
      rect(12, 10 + bob + armSwing, 2, 2, c.blue); rect(13, 12 + bob + armSwing, 1, 1, c.skin);
    }
    if (direction === 'up') {
      // Overpaint the front details with the jacket back and cyan ronin crest.
      rect(4, 8 + bob, 8, 5, c.blueDeep);
      rect(5, 9 + bob, 6, 2, c.jacket);
      rect(6, 10 + bob, 4, 1, c.cyan);
      px(7, 11 + bob, c.white); px(8, 11 + bob, c.white);
    }

    // Motion-specific VFX stay within the transparent 16×16 cell.
    if (kind === 'melee' && index >= 1) {
      px(12, 7, c.cyan); rect(13, 6, 2, 1, c.cyan); px(14, 5, c.white);
      if (index >= 2) { px(15, 7, c.white); px(14, 8, c.cyan); }
    }
    if (kind === 'ranged' && index >= 2) { rect(14, 9, 2, 1, c.cyan); px(15, 8, c.white); }
    if (kind === 'skill' && index >= 1) {
      px(2, 7, c.purpleLight); px(13, 6, c.cyan); px(3, 12, c.cyan);
      if (index >= 2) { rect(2, 13, 12, 1, c.cyanDeep); px(3, 12, c.white); px(12, 12, c.purpleLight); }
      if (index >= 3) { px(4, 5, c.purple); px(12, 5, c.cyan); }
    }
    if (kind === 'hurt') { px(2, 7, c.purpleLight); px(13, 6, c.white); if (index === 1) px(14, 5, c.pink); }
    if (kind === 'victory') { rect(13, 5, 1, 3, c.cyan); px(12, 5, c.white); px(14, 4, c.purpleLight); }
    if (kind === 'beat' && index % 2) { px(2, 8, c.cyan); px(13, 7, c.purpleLight); }

    if (direction === 'left') ctx.restore();
  }

  return { WIDTH, HEIGHT, animations, directions, drawSprite };
});
