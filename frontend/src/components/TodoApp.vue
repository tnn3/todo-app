<script setup lang="ts">
import { computed, onMounted, ref } from "vue"

type Filter = "all" | "active" | "completed"

interface Todo {
  id: number
  title: string
  completed: boolean
}

const todos = ref<Todo[]>([])
const newTodo = ref("")
const filter = ref<Filter>("all")
const loading = ref(true)
const error = ref<string | null>(null)

const remainingCount = computed(() => todos.value.filter((todo) => !todo.completed).length)
const completedCount = computed(() => todos.value.length - remainingCount.value)

const filteredTodos = computed(() => {
  if (filter.value === "active") {
    return todos.value.filter((todo) => !todo.completed)
  }

  if (filter.value === "completed") {
    return todos.value.filter((todo) => todo.completed)
  }

  return todos.value
})

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    headers: {
      "Content-Type": "application/json",
      ...init?.headers,
    },
    ...init,
  })

  if (!response.ok) {
    throw new Error(`Request failed with status ${response.status}`)
  }

  return (await response.json()) as T
}

async function loadTodos() {
  loading.value = true
  error.value = null

  try {
    todos.value = await requestJson<Todo[]>("/api/todos")
  } catch (e) {
    error.value = e instanceof Error ? e.message : "Failed to load todos"
  } finally {
    loading.value = false
  }
}

async function addTodo() {
  const title = newTodo.value.trim()

  if (!title) {
    return
  }

  error.value = null

  try {
    const todo = await requestJson<Todo>("/api/todos", {
      method: "POST",
      body: JSON.stringify({ title }),
    })
    todos.value.unshift(todo)
    newTodo.value = ""
  } catch (e) {
    error.value = e instanceof Error ? e.message : "Failed to add todo"
  }
}

async function updateTodo(todo: Todo, event: Event) {
  const completed = (event.target as HTMLInputElement).checked
  const originalCompleted = todo.completed
  todo.completed = completed
  error.value = null

  try {
    const updatedTodo = await requestJson<Todo>(`/api/todos/${todo.id}`, {
      method: "PATCH",
      body: JSON.stringify({ completed }),
    })
    Object.assign(todo, updatedTodo)
  } catch (e) {
    todo.completed = originalCompleted
    error.value = e instanceof Error ? e.message : "Failed to update todo"
  }
}

async function removeTodo(id: number) {
  const originalTodos = todos.value
  todos.value = todos.value.filter((todo) => todo.id !== id)
  error.value = null

  try {
    const response = await fetch(`/api/todos/${id}`, { method: "DELETE" })

    if (!response.ok) {
      throw new Error(`Request failed with status ${response.status}`)
    }
  } catch (e) {
    todos.value = originalTodos
    error.value = e instanceof Error ? e.message : "Failed to delete todo"
  }
}

async function clearCompleted() {
  const originalTodos = todos.value
  todos.value = todos.value.filter((todo) => !todo.completed)
  error.value = null

  try {
    const response = await fetch("/api/todos/completed", { method: "DELETE" })

    if (!response.ok) {
      throw new Error(`Request failed with status ${response.status}`)
    }
  } catch (e) {
    todos.value = originalTodos
    error.value = e instanceof Error ? e.message : "Failed to clear completed todos"
  }
}

onMounted(loadTodos)
</script>

<template>
  <main class="app-shell">
    <section class="todo-panel" aria-labelledby="app-title">
      <header class="app-header">
        <div>
          <p class="eyebrow">Today</p>
          <h1 id="app-title">Todo List</h1>
        </div>
        <div class="task-count" aria-live="polite">
          <strong>{{ remainingCount }}</strong>
          <span>{{ remainingCount === 1 ? "task" : "tasks" }} left</span>
        </div>
      </header>

      <form class="todo-form" @submit.prevent="addTodo">
        <input
          v-model="newTodo"
          type="text"
          placeholder="Add a task"
          aria-label="Add a task"
          autocomplete="off"
        />
        <button type="submit">Add</button>
      </form>

      <div v-if="error" class="status error">{{ error }}</div>
      <div v-else-if="loading" class="status">Loading tasks...</div>

      <div v-if="!loading" class="toolbar">
        <div class="filters" aria-label="Task filters">
          <button :class="{ active: filter === 'all' }" type="button" @click="filter = 'all'">
            All
          </button>
          <button :class="{ active: filter === 'active' }" type="button" @click="filter = 'active'">
            Active
          </button>
          <button
            :class="{ active: filter === 'completed' }"
            type="button"
            @click="filter = 'completed'"
          >
            Done
          </button>
        </div>
        <button
          class="clear-button"
          type="button"
          :disabled="completedCount === 0"
          @click="clearCompleted"
        >
          Clear done
        </button>
      </div>

      <ul v-if="!loading && filteredTodos.length" class="todo-list">
        <li v-for="todo in filteredTodos" :key="todo.id" :class="{ completed: todo.completed }">
          <label>
            <input :checked="todo.completed" type="checkbox" @change="updateTodo(todo, $event)" />
            <span>{{ todo.title }}</span>
          </label>
          <button type="button" aria-label="Delete task" @click="removeTodo(todo.id)">
            Delete
          </button>
        </li>
      </ul>

      <div v-else-if="!loading" class="empty-state">
        <h2>No tasks here</h2>
        <p>Add a task or switch filters to see what is next.</p>
      </div>
    </section>
  </main>
</template>

<style scoped>
.app-shell {
  width: min(100%, 860px);
  margin: 0 auto;
  padding: 3rem 1.5rem;
}

.todo-panel {
  overflow: hidden;
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 16px;
  background: rgba(255, 255, 255, 0.06);
  box-shadow: 0 24px 70px rgba(0, 0, 0, 0.24);
  backdrop-filter: blur(12px);
}

.app-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 2rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.eyebrow {
  color: #9ca3af;
  font-size: 0.78rem;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

h1 {
  margin-top: 0.3rem;
  font-size: 2.4rem;
  font-weight: 700;
  line-height: 1.1;
  background: linear-gradient(90deg, #a78bfa, #7dd3fc);
  background-clip: text;
  -webkit-text-fill-color: transparent;
}

.task-count {
  min-width: 7.5rem;
  padding: 0.8rem 1rem;
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.05);
  text-align: right;
}

.task-count strong {
  display: block;
  font-size: 1.6rem;
  line-height: 1;
}

.task-count span {
  color: #9ca3af;
  font-size: 0.85rem;
}

.todo-form {
  display: grid;
  grid-template-columns: 1fr auto;
  gap: 0.75rem;
  padding: 1rem 2rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.todo-form input {
  min-width: 0;
  height: 2.75rem;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 8px;
  padding: 0 0.9rem;
  color: #e0e0e0;
  background: rgba(255, 255, 255, 0.08);
}

.todo-form input::placeholder {
  color: #9ca3af;
}

.todo-form input:focus {
  border-color: #7dd3fc;
  box-shadow: 0 0 0 3px rgba(125, 211, 252, 0.16);
  outline: none;
}

.todo-form button,
.filters button,
.clear-button,
.todo-list button {
  min-height: 2.5rem;
  border: 1px solid transparent;
  border-radius: 8px;
  padding: 0 1rem;
  font-weight: 700;
}

.todo-form button {
  color: #0f0c29;
  background: #7dd3fc;
}

.todo-form button:hover {
  background: #a78bfa;
}

.toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 2rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.status {
  padding: 1rem 2rem;
  color: #9ca3af;
  text-align: center;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.status.error {
  color: #f87171;
}

.filters {
  display: flex;
  gap: 0.35rem;
}

.filters button,
.clear-button {
  color: #d1d5db;
  background: rgba(255, 255, 255, 0.05);
  border-color: rgba(255, 255, 255, 0.1);
}

.filters button.active {
  color: #0f0c29;
  background: #a78bfa;
  border-color: #a78bfa;
}

.clear-button:disabled {
  color: #6b7280;
  background: rgba(255, 255, 255, 0.03);
}

.todo-list {
  list-style: none;
  padding: 0;
}

.todo-list li {
  display: grid;
  grid-template-columns: 1fr auto;
  align-items: center;
  gap: 1rem;
  min-height: 4.25rem;
  padding: 0.85rem 2rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
}

.todo-list li:hover {
  background: rgba(255, 255, 255, 0.04);
}

.todo-list li:last-child {
  border-bottom: 0;
}

.todo-list label {
  display: flex;
  align-items: center;
  gap: 0.8rem;
  min-width: 0;
}

.todo-list input[type="checkbox"] {
  width: 1.15rem;
  height: 1.15rem;
  accent-color: #a78bfa;
  flex: 0 0 auto;
}

.todo-list span {
  overflow-wrap: anywhere;
  color: #e0e0e0;
  font-size: 1rem;
}

.todo-list li.completed span {
  color: #9ca3af;
  text-decoration: line-through;
}

.todo-list button {
  color: #fca5a5;
  background: rgba(248, 113, 113, 0.08);
  border-color: rgba(248, 113, 113, 0.18);
}

.todo-list button:hover {
  background: rgba(248, 113, 113, 0.14);
}

.empty-state {
  padding: 3rem 2rem;
  text-align: center;
}

.empty-state h2 {
  font-size: 1.2rem;
}

.empty-state p {
  margin-top: 0.35rem;
  color: #9ca3af;
}

@media (max-width: 620px) {
  .app-shell {
    padding: 1rem;
  }

  .app-header,
  .toolbar {
    align-items: stretch;
    flex-direction: column;
  }

  .task-count {
    text-align: left;
  }

  .todo-form {
    grid-template-columns: 1fr;
  }

  .todo-form,
  .toolbar,
  .todo-list li,
  .app-header {
    padding-inline: 1rem;
  }

  .filters {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
  }

  .clear-button {
    width: 100%;
  }

  .todo-list li {
    grid-template-columns: 1fr;
    align-items: start;
  }

  .todo-list button {
    width: 100%;
  }
}
</style>
