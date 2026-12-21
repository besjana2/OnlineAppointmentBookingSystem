import * as Header from './components/Header.js'
import * as Auth from './components/Auth.js'
import * as MyVisits from './components/MyVisits.js'
import * as Schedule from './components/Schedule.js'
import * as Decision from './components/Decision.js'
import * as Summary from './components/Summary.js'
import * as History from './components/History.js'
import * as DoctorForm from './components/DoctorForm.js'
import * as DoctorDirectory from './components/DoctorDirectory.js'
import * as SlotForm from './components/SlotForm.js'
import { $, notify } from './shared/dom.js'
import { createApi } from './shared/api.js'
import { createMutation } from './shared/appointments.js'

// Templates are static. User content is rendered with textContent.
$('app').innerHTML = /* HTML */ `
  ${Header.template}
  <main>
    <div role="status" id="msg"></div>
    ${Auth.template}
    <div id="panel" hidden>
      ${Summary.template} ${DoctorDirectory.template} ${MyVisits.template}
      ${Schedule.template} ${History.template}
    </div>
    <footer>Prototip universitar · Përdor vetëm të dhëna fiktive</footer>
  </main>
  ${SlotForm.template} ${DoctorForm.template} ${Decision.template}
`

const state = { role: 'patient', slots: [], from: 0 }
const api = createApi(() => showSession(null))
const change = createMutation({ api, state, reload })
const ask = Decision.createDecision(state, change)
const calendar = Schedule.createSchedule({ state, ask, reload })
Auth.bindAuth(api, reload)
Header.bindLogout(api)
const editDoctor = DoctorForm.bindDoctorForm(api, reload)
SlotForm.bindSlotForm({ api, state, reload, select: calendar.select })

function showSession(user) {
  Header.setUser(user)
  $('panel').hidden = !user
  $('auth').hidden = !!user
}

function selectMove(id) {
  state.from = id
  MyVisits.renderVisits(state, selectMove, ask)
  calendar.render()
  if (id) $('schedule').scrollIntoView({ block: 'start' })
}

async function reload() {
  const data = await api('list')
  const [history, doctors] = await Promise.all([
    api('history'),
    data.role === 'staff' ? api('doctors') : [],
  ])
  state.role = data.role
  state.slots = data.slots
  if (!state.slots.some((s) => s.state === 'mine' && s.id === state.from))
    state.from = 0
  DoctorDirectory.renderDirectory(doctors, state.role === 'staff', editDoctor)
  History.renderHistory(history, state.role)
  Summary.renderSummary(state, ask)
  MyVisits.renderVisits(state, selectMove, ask)
  calendar.select()
  showSession(data.user)
}
reload().catch(() => showSession(null))
