import { screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { categories, ok } from '../test/mockApi'
import { adminUser, makeTask, renderWithProviders } from '../test/renderWithProviders'
import { CategoriesPage } from './CategoriesPage'

const [work, study] = categories

describe('CategoriesPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows each category with its task counts and a link to its tasks', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
      if (url === '/api/categories') return ok(categories)
      if (url === '/api/tasks') {
        const tasks = [
          makeTask({ id: 'd0000000-0000-4000-8000-000000000001', categoryId: work.id }),
          makeTask({
            id: 'd0000000-0000-4000-8000-000000000002',
            categoryId: work.id,
            status: 'Completed',
          }),
          makeTask({ id: 'd0000000-0000-4000-8000-000000000003', categoryId: study.id }),
        ]
        return ok({ items: tasks, page: 1, pageSize: 100, totalCount: 3, totalPages: 1 })
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    renderWithProviders(<CategoriesPage />, { user: adminUser, path: '/admin/categories' })

    const workRow = (await screen.findByText(work.name)).closest('tr')!
    await vi.waitFor(() =>
      expect(
        within(workRow)
          .getAllByRole('cell')
          .map((cell) => cell.textContent),
      ).toEqual([work.name, '2', '1', '1', '67%', 'View tasks']),
    )
    expect(screen.getByRole('link', { name: `View ${study.name} tasks` })).toHaveAttribute(
      'href',
      `/admin/tasks?categoryId=${study.id}`,
    )
  })

  it('says when the counts cover only the loaded tasks, and labels them so', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/categories') return ok(categories)
      if (url === '/api/tasks') {
        const { page } = config?.params as { page: number }
        const task = makeTask({
          id: `d0000000-0000-4000-8000-0000000000${String(page).padStart(2, '0')}`,
          categoryId: work.id,
        })
        return ok({ items: [task], page, pageSize: 100, totalCount: 1500, totalPages: 15 })
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    renderWithProviders(<CategoriesPage />, { user: adminUser, path: '/admin/categories' })

    expect(
      await screen.findByText(/These figures cover the first 10 of 1,500 tasks/),
    ).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Loaded tasks' })).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Share of loaded tasks' })).toBeInTheDocument()
    expect(
      screen.queryByRole('columnheader', { name: 'Share of all tasks' }),
    ).not.toBeInTheDocument()
  })

  it('presents the counts as complete when every task was loaded', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
      if (url === '/api/categories') return ok(categories)
      if (url === '/api/tasks') {
        return ok({ items: [makeTask()], page: 1, pageSize: 100, totalCount: 1, totalPages: 1 })
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    renderWithProviders(<CategoriesPage />, { user: adminUser, path: '/admin/categories' })

    expect(
      await screen.findByRole('columnheader', { name: 'Share of all tasks' }),
    ).toBeInTheDocument()
    await screen.findByText('100%')
    expect(screen.queryByText(/These figures cover/)).not.toBeInTheDocument()
  })
})
