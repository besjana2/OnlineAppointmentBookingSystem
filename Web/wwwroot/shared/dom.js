export const $ = (id) => document.getElementById(id)

export function element(tag, text, className) {
  const node = document.createElement(tag)
  node.textContent = text
  if (className) node.className = className
  return node
}

export function displayTime(start) {
  const [date, time] = start.split(' ')
  return date.split('-').reverse().join('.') + ' · ' + time
}

export function notify(message) {
  $('msg').textContent = message
}
