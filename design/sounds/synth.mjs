// 音を計算で作るための部品。外部の素材もパッケージも使わない。
import { writeFileSync } from 'node:fs'

export const RATE = 44100

const DECAY_60DB = 6.91
const BYTES_PER_SAMPLE = 2

/** 毎回同じ音になるように、種を決めて使う乱数（mulberry32）。 */
export function random(seed) {
  let state = seed | 0
  return () => {
    state = (state + 0x6d2b79f5) | 0
    let t = Math.imul(state ^ (state >>> 15), 1 | state)
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

const samples = seconds => Math.round(seconds * RATE)

export const pitchOf = note => 440 * 2 ** ((note - 69) / 12)

export const silence = seconds => [new Float32Array(samples(seconds)), new Float32Array(samples(seconds))]

/** 左右の音に、別の音を重ねる。pan は -1 が左、1 が右。 */
export function lay(target, sound, at = 0, gain = 1, pan = 0) {
  const start = samples(at)
  const angle = ((pan + 1) * Math.PI) / 4
  const gains = [Math.cos(angle) * Math.SQRT2 * gain, Math.sin(angle) * Math.SQRT2 * gain]
  const sides = sound instanceof Float32Array ? [sound, sound] : sound
  sides.forEach((side, c) => {
    const end = Math.min(side.length, target[c].length - start)
    for (let i = 0; i < end; i++) target[c][start + i] += side[i] * gains[c]
  })
}

/** たたいた物の響き。parts は [周波数, 強さ, 消えるまでの秒数] の並び。 */
export function struck(parts, seconds, attack = 0.001) {
  const out = new Float32Array(samples(seconds))
  for (const [frequency, amount, decay] of parts) {
    for (let i = 0; i < out.length; i++) {
      const t = i / RATE
      out[i] += amount * Math.sin(2 * Math.PI * frequency * t) * Math.exp((-DECAY_60DB * t) / decay)
    }
  }
  return out.map((value, i) => value * Math.min(1, i / RATE / attack) * Math.min(1, (out.length - i) / samples(0.01)))
}

export function hiss(seconds, decay, attack, seed) {
  const next = random(seed)
  return new Float32Array(samples(seconds)).map((_, i) => {
    const t = i / RATE
    return (next() * 2 - 1) * Math.min(1, t / attack) * Math.exp((-DECAY_60DB * t) / decay)
  })
}

/** kind は low（低い音だけ残す）・high（高い音だけ残す）・band（その高さだけ残す）。 */
export function filter(sound, kind, frequency, q = Math.SQRT1_2) {
  const w = (2 * Math.PI * frequency) / RATE
  const cos = Math.cos(w)
  const alpha = Math.sin(w) / 2 / q
  const [b0, b1, b2] = {
    low: [(1 - cos) / 2, 1 - cos, (1 - cos) / 2],
    high: [(1 + cos) / 2, -1 - cos, (1 + cos) / 2],
    band: [alpha, 0, -alpha],
  }[kind]
  const out = new Float32Array(sound.length)
  let [x1, x2, y1, y2] = [0, 0, 0, 0]
  for (let i = 0; i < sound.length; i++) {
    const y = (b0 * sound[i] + b1 * x1 + b2 * x2 + 2 * cos * y1 - (1 - alpha) * y2) / (1 + alpha)
    ;[x2, x1, y2, y1] = [x1, sound[i], y1, y]
    out[i] = y
  }
  return out
}

/** [音, 強さ] の並びを 1 つにまとめる。 */
export function blend(...layers) {
  const out = new Float32Array(Math.max(...layers.map(([sound]) => sound.length)))
  for (const [sound, gain] of layers) for (let i = 0; i < sound.length; i++) out[i] += sound[i] * gain
  return out
}

/** 長さの違う 8 本の遅れを混ぜて、部屋の響きを付ける。 */
export function resonate(stereo, seconds, damping, amount) {
  const lengths = [1129, 1367, 1583, 1777, 2003, 2269, 2503, 2741]
  const lines = lengths.map(length => new Float32Array(length))
  const gains = lengths.map(length => 10 ** ((-3 * length) / RATE / seconds))
  const smoothed = new Float64Array(lengths.length)
  const out = stereo.map(side => new Float32Array(side.length))
  for (let i = 0; i < stereo[0].length; i++) {
    const heard = lines.map((line, k) => line[i % lengths[k]])
    const mean = heard.reduce((sum, value) => sum + value, 0) / 4
    const wet = [0, 0]
    heard.forEach((value, k) => {
      smoothed[k] += ((value - mean) * gains[k] - smoothed[k]) * (1 - damping)
      lines[k][i % lengths[k]] = smoothed[k] + stereo[k % 2][i] * 0.35
      wet[k % 2] += value
    })
    out.forEach((side, c) => (side[i] = stereo[c][i] + wet[c] * amount))
  }
  return out
}

const peakOf = stereo => stereo.reduce((peak, side) => side.reduce((max, value) => Math.max(max, Math.abs(value)), peak), 0)

/** いちばん大きい所を、決めた大きさ（dB）に合わせる。 */
export function level(stereo, decibels) {
  const gain = 10 ** (decibels / 20) / peakOf(stereo)
  return stereo.map(side => side.map(value => value * gain))
}

/** 聞こえなくなったあとを切り、ぷつっと鳴らないように終わりを絞る。 */
export function trim(stereo, floor = 0.0006, fade = 0.03) {
  const last = Math.max(...stereo.map(side => side.findLastIndex(value => Math.abs(value) > floor)))
  const length = Math.min(stereo[0].length, last + samples(fade))
  return stereo.map(side => side.slice(0, length).map((value, i) => value * Math.min(1, (length - 1 - i) / samples(fade))))
}

/** 半分の速さで記録しても音が濁らないように、高い音を落としてから間引く。 */
export function halve(stereo) {
  return stereo.map(side => {
    const smooth = filter(filter(side, 'low', 9000, 0.54), 'low', 9000, 1.31)
    return smooth.filter((_, i) => i % 2 === 0)
  })
}

export function save(path, stereo, rate = RATE) {
  const channels = stereo.length
  const size = stereo[0].length * channels * BYTES_PER_SAMPLE
  const file = Buffer.alloc(44 + size)
  file.write('RIFF', 0)
  file.writeUInt32LE(36 + size, 4)
  file.write('WAVEfmt ', 8)
  file.writeUInt32LE(16, 16)
  file.writeUInt16LE(1, 20)
  file.writeUInt16LE(channels, 22)
  file.writeUInt32LE(rate, 24)
  file.writeUInt32LE(rate * channels * BYTES_PER_SAMPLE, 28)
  file.writeUInt16LE(channels * BYTES_PER_SAMPLE, 32)
  file.writeUInt16LE(8 * BYTES_PER_SAMPLE, 34)
  file.write('data', 36)
  file.writeUInt32LE(size, 40)
  stereo.forEach((side, c) => {
    side.forEach((value, i) => file.writeInt16LE(Math.round(Math.max(-1, Math.min(1, value)) * 32767), 44 + (i * channels + c) * BYTES_PER_SAMPLE))
  })
  writeFileSync(path, file)
}
