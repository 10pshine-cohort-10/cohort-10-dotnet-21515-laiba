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
})
