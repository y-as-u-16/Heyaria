// アプリの効果音と曲を作り、Assets/Heyaria/Sounds に書き出す。
// 使い方: node design/sounds/make.mjs
import { mkdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { RATE, blend, filter, halve, hiss, lay, level, pitchOf, random, resonate, save, silence, struck, trim } from './synth.mjs'

const folder = fileURLToPath(new URL('../../Assets/Heyaria/Sounds/', import.meta.url))

const inRoom = (write, seconds, echo, damping, amount) => {
  const dry = silence(seconds)
  write((sound, at, gain, pan) => lay(dry, sound, at, gain, pan))
  return resonate(dry, echo, damping, amount)
}

const kalimba = (note, seconds = 2.2) => {
  const pitch = pitchOf(note)
  const tine = struck([[pitch, 1, seconds], [pitch * 2, 0.12, seconds * 0.5], [pitch * 5.42, 0.1, 0.18], [pitch * 8.9, 0.04, 0.07]], seconds, 0.002)
  return blend([tine, 1], [filter(hiss(0.05, 0.03, 0.001, note), 'band', 1500, 1), 0.15])
}

const wood = (pitch, length, brightness) => blend(
  [struck([[pitch, 1, 0.16 * length], [pitch * 2.31, 0.7, 0.11 * length], [pitch * 4.1, 0.4 * brightness, 0.07 * length], [pitch * 6.7, 0.2 * brightness, 0.04 * length]], 0.4), 0.8],
  [filter(hiss(0.12, 0.05, 0.001, 5), 'low', 1800), 0.5],
)

const cloth = (seed, brightness) => blend(
  [filter(filter(hiss(0.4, 0.28, 0.018, seed), 'low', brightness), 'high', 180), 1.6],
  [struck([[150, 1, 0.16], [235, 0.5, 0.12]], 0.3, 0.008), 0.5],
)

const roll = (notes, gap, seconds) => add => notes.forEach((note, i) => add(kalimba(note, seconds), i * gap, 0.8, (i - (notes.length - 1) / 2) * 0.15))

const effects = {
  lift: [inRoom(add => add(blend([filter(filter(hiss(0.2, 0.2, 0.05, 21), 'low', 2200), 'high', 400), 1], [wood(520, 0.4, 0.3), 0.25])), 0.6, 0.25, 0.6, 0.2), -20],
  place_wood: [inRoom(add => add(wood(330, 1, 0.7)), 0.9, 0.35, 0.5, 0.25), -10],
  place_cloth: [inRoom(add => add(cloth(3, 1500)), 0.9, 0.3, 0.6, 0.2), -11],
  turn: [inRoom(add => { add(wood(430, 0.6, 0.5), 0, 0.6, -0.1); add(wood(500, 0.6, 0.5), 0.075, 0.9, 0.1) }, 0.8, 0.3, 0.5, 0.22), -15],
  refuse: [inRoom(add => { add(filter(wood(210, 0.7, 0.2), 'low', 1100), 0, 1); add(filter(wood(188, 0.7, 0.2), 'low', 1100), 0.11, 0.8) }, 0.8, 0.25, 0.7, 0.15), -13],
  wish: [inRoom(add => { add(kalimba(74), 0, 0.8, -0.15); add(kalimba(81), 0.11, 0.9, 0.15) }, 2.8, 1.2, 0.45, 0.3), -12],
  hand_over: [inRoom(add => { roll([62, 69, 74, 78, 81], 0.12, 3)(add); add(kalimba(86, 3.2), 0.8, 0.7); add(kalimba(74, 3.2), 0.8, 0.5) }, 4.2, 1.6, 0.45, 0.35), -9],
  gift: [inRoom(roll([81, 86, 90], 0.09, 1.8), 2.8, 1.3, 0.35, 0.35), -13],
  opened: [inRoom(add => { add(kalimba(78, 1.8), 0, 0.8, -0.2); add(kalimba(83, 1.8), 0.2, 0.7); add(kalimba(86, 2.2), 0.4, 0.8, 0.2) }, 3.2, 1.4, 0.4, 0.35), -13],
}

const MUSIC_SECONDS = 48
// [秒, 音の高さ]。低い音から入り、間を広く空ける
const MELODY = [
  [0, 62], [0.75, 69], [1.5, 74], [3, 76], [4.5, 69], [6, 59], [6.75, 66], [7.5, 74], [9.75, 71],
  [12, 55], [12.75, 62], [13.5, 71], [15, 74], [16.5, 69], [18, 57], [18.75, 64], [19.5, 73], [21, 76],
  [24, 62], [24.75, 69], [25.5, 78], [27, 76], [28.5, 74], [30, 59], [30.75, 66], [32.25, 69], [33.75, 66],
  [36, 55], [36.75, 62], [37.5, 74], [39, 71], [40.5, 69], [42, 57], [42.75, 64], [43.5, 69], [45, 73],
]
const BIRDS = [[5, 1], [10.6, 2], [20.3, 4], [29.6, 3], [34.8, 5], [46.2, 2]]

function bird(seed) {
  const next = random(seed)
  const song = silence(1.2)
  const count = 2 + Math.floor(next() * 3)
  const base = 2900 + next() * 900
  for (let k = 0; k < count; k++) {
    let phase = 0
    const chirp = new Float32Array(Math.round(0.09 * RATE)).map((_, i, all) => {
      const along = i / all.length
      phase += (2 * Math.PI * (base + 700 * Math.sin(along * Math.PI) - 300 * along)) / RATE
      return Math.sin(phase) * Math.sin(along * Math.PI) ** 2
    })
    lay(song, chirp, k * (0.13 + next() * 0.05))
  }
  return song
}

function breeze(seed, seconds) {
  const next = random(seed)
  const length = Math.round(seconds * RATE)
  const fade = Math.round(1.5 * RATE)
  let drift = 0
  const long = new Float32Array(length + fade).map(() => (drift = drift * 0.985 + (next() * 2 - 1) * 0.12))
  // 終わりの続きを頭に重ね、繰り返しの継ぎ目を消す
  return long.slice(0, length).map((value, i) => (i < fade ? value * Math.sqrt(i / fade) + long[length + i] * Math.sqrt(1 - i / fade) : value))
}

/** 2 周ぶん作って 2 周目だけを残すと、前の周の響きが頭に重なり、繰り返しても途切れない。 */
function music() {
  const twice = silence(MUSIC_SECONDS * 2)
  for (const start of [0, MUSIC_SECONDS]) {
    const next = random(9)
    for (const [at, note] of MELODY) lay(twice, kalimba(note, 3), start + at + next() * 0.02, 0.3, next() - 0.5)
    for (const [at, seed] of BIRDS) lay(twice, bird(seed), start + at, 0.035, next() * 1.4 - 0.7)
  }
  twice.forEach((side, c) => {
    const once = breeze(40 + c, MUSIC_SECONDS)
    const wind = new Float32Array(side.length).map((_, i) => once[i % once.length])
    filter(filter(wind, 'low', 700), 'high', 120).forEach((value, i) => {
      side[i] += value * 0.1 * (0.6 + 0.4 * Math.sin((4 * Math.PI * i) / once.length + c))
    })
  })
  return halve(resonate(twice, 2.2, 0.4, 0.4)).map(side => side.slice(side.length / 2))
}

mkdirSync(folder, { recursive: true })
for (const [name, [sound, decibels]] of Object.entries(effects)) save(`${folder}${name}.wav`, trim(level(sound, decibels)))
save(`${folder}music.wav`, level(music(), -16), RATE / 2)
