import { $, element, notify } from '../shared/dom.js'

export const template = /* HTML */ `
  <section id="schedule">
    <small id="roleLabel"></small>
    <div class="row">
      <h1 id="title"></h1>
      <button id="addSlot" class="primary" hidden>+ Shto orar</button>
    </div>
    <div class="filters">
      <label
        >Mjeku<select
          id="doctor"
          aria-label="Mjeku"
          aria-describedby="doctorInfo"
        ></select
        ><span id="doctorInfo"></span></label
      ><label>Data<select id="day" aria-label="Data"></select></label
      ><button id="refresh">
        <svg viewBox="0 0 24 24">
          <path d="M20 10a8 8 0 1 0-1 7M20 4v6h-6" /></svg
        >Rifresko
      </button>
    </div>
    <p id="hint"></p>
    <div id="grid"></div>
  </section>
`

function options(id, values) {
  const el = $(id),
    old = el.value
  el.replaceChildren(
    ...[...new Set(values)].map(
      (v) => new Option(id === 'day' ? v.split('-').reverse().join('.') : v, v),
    ),
  )
  if (values.includes(old)) el.value = old
}

export function createSchedule({ state, ask, reload }) {
  function syncDays() {
    options(
      'day',
      state.slots
        .filter((s) => s.doctor === $('doctor').value)
        .map((s) => s.start.slice(0, 10)),
    )
  }
  function select(doctor, day) {
    options(
      'doctor',
      state.slots.map((s) => s.doctor),
    )
    for (const opt of $('doctor').options) {
      const item = state.slots.find((s) => s.doctor === opt.value)
      if (item.accepting === false) opt.textContent += ' (pa rezervime të reja)'
    }
    if (doctor) $('doctor').value = doctor
    syncDays()
    if (day) $('day').value = day
    render()
  }
  function render() {
    const { slots, role, from } = state
    const staff = role === 'staff',
      doctor = role === 'doctor'
    $('roleLabel').textContent = {
      staff: 'ADMINISTRATOR',
      doctor: 'MJEK',
      patient: 'PACIENT',
    }[role]
    $('doctorInfo').textContent =
      slots.find((s) => s.doctor === $('doctor').value)?.specialty || ''
    $('addSlot').hidden = !staff
    $('title').textContent = doctor
      ? 'Orari im'
      : staff
        ? 'Menaxho orarin'
        : from
          ? 'Zgjidh terminin e ri'
          : 'Zgjidh një termin'
    $('hint').textContent = doctor
      ? 'Mund të mbyllësh ose të rihapësh vetëm oraret e tua pa rezervim.'
      : staff
        ? 'Kliko një orar të lirë për ta mbyllur ose një të mbyllur për ta hapur.'
        : from
          ? 'Po ndryshon vizitën e datës ' +
            slots.find((s) => s.id === from)?.start
          : 'Zgjidh mjekun, datën dhe orën e vizitës.'

    const grid = $('grid')
    grid.replaceChildren()
    const labels = {
      free: 'I lirë',
      closed: 'Mbyllur',
      mine: 'I yti',
      busy: 'I zënë',
    }
    for (const slot of slots.filter(
      (s) =>
        s.doctor === $('doctor').value && s.start.startsWith($('day').value),
    )) {
      const button = element('button', '')
      button.dataset.state = slot.state
      button.disabled =
        slot.accepting === false ||
        (slot.state !== 'free' &&
          !((staff || doctor) && slot.state === 'closed'))
      const status =
        slot.status === 'confirmed'
          ? ' ✓'
          : slot.status === 'pending'
            ? ' (në pritje)'
            : ''
      button.append(
        element('strong', slot.start.slice(11)),
        slot.patient ? slot.patient + status : labels[slot.state],
      )
      const operation =
        staff || doctor
          ? slot.state === 'free'
            ? 'close'
            : 'open'
          : from
            ? 'move'
            : 'book'
      button.onclick = () => ask(operation, slot)
      grid.append(button)
    }
  }
  $('doctor').onchange = () => {
    syncDays()
    render()
  }
  $('day').onchange = render
  $('refresh').onclick = () => reload().catch((error) => notify(error.message))
  return { select, render }
}
