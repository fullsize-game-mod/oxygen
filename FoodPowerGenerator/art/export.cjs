// 修改 SVG 后手动运行，构建和游戏运行都不需要 sharp。
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')
const exportKanim = require('../../Shared/exportKanim.cjs')
const name = 'fpg_apple_mill'
const directory = path.join(__dirname, '..', 'anim', 'assets', name)
const template = fs.readFileSync(path.join(__dirname, 'mill.svg'), 'utf8')
const cycle = Array.from({length: 14}, (_, i) => i + 2)
const clips = {
  place: [1], ui: [1], off: [0], on: [1], idle: [1],
  working_pre: [1, 2, 3], working_loop: cycle, working_pst: [15, 2, 1],
  working: cycle, pre: [1, 2, 3], loop: cycle, pst: [15, 2, 1]
}

function draw(index) {
  const active = index >= 2
  const phase = active ? (index - 2) / cycle.length : 0
  const pulse = Math.sin(phase * 2 * Math.PI)
  const needle = active ? 38 + 6 * pulse : index ? -39 : -62
  // 两个六齿滚刀反向向内送料，飞轮转速为滚刀的两倍。整周期转过整数个齿距。
  const angle = phase * 120
  return template
    .replace('translate(88 306)', `translate(88 306) rotate(${angle})`)
    .replace('rotate(30)', `rotate(${30 - angle})`)
    .replace('translate(332 270)', `translate(332 270) rotate(${2 * angle})`)
    .replace('id="needle"', `id="needle" transform="rotate(${needle} 332 123)"`)
    .replace('#86ffb6', active ? '#86ffb6' : index ? '#ffb249' : '#51516b')
    .replace('#173049', active ? '#087d86' : '#173049')
    .replace('#fff486', active ? '#ffffbc' : index ? '#ffc854' : '#918698')
    .replace('id="charge"', `id="charge" opacity="${active ? 0.82 + 0.18 * pulse : 1}"`)
}

const tiles = [0, 1, ...cycle].map(i => ({left: i % 4 * 256 + 4, top: Math.floor(i / 4) * 256 + 4}))
exportKanim({sharp, directory, name, symbol: 'mill', clips, draw, tiles, size: 1024,
  width: 600, height: 600, pixelWidth: 248, pixelHeight: 248})
