import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Skeleton, StatCard } from '@/components/ui'
import { dashboardService } from '@/services'
import { formatMoney, formatNumber } from '@/utils/format'
import { useAuth } from '@/context/AuthContext'

export default function DashboardPage() {
  const { admin } = useAuth()
  const navigate = useNavigate()
  const { data, isLoading } = useQuery({
    queryKey: ['dashboard-stats'],
    queryFn: dashboardService.stats,
  })

  return (
    <div>
      <PageHeader
        title={`مرحباً، ${admin?.fullName || admin?.username || ''}`}
        subtitle="ملخص سريع لحالة الموظفين والحضور والمالية اليوم"
      />
      {isLoading || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {Array.from({ length: 8 }).map((_, i) => (
            <Skeleton key={i} className="h-28" />
          ))}
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <StatCard label="إجمالي الموظفين" value={formatNumber(data.totalEmployees)} onClick={() => navigate('/employees')} accent="brand" />
          <StatCard label="حاضرون اليوم" value={formatNumber(data.presentToday)} onClick={() => navigate('/attendance')} accent="success" />
          <StatCard label="غائبون اليوم" value={formatNumber(data.absentToday)} onClick={() => navigate('/attendance')} accent="danger" />
          <StatCard label="متأخرون اليوم" value={formatNumber(data.lateToday)} onClick={() => navigate('/attendance')} accent="warning" />
          <StatCard label="إجمالي الرواتب" value={formatMoney(data.payrollTotal)} onClick={() => navigate('/payroll')} accent="slate" />
          <StatCard label="رواتب مدفوعة" value={formatMoney(data.payrollPaid)} onClick={() => navigate('/payroll')} accent="success" />
          <StatCard label="أقساط متأخرة" value={formatNumber(data.overdueInstallments)} onClick={() => navigate('/loans')} accent="danger" />
          <StatCard label="مكافآت مستحقة" value={formatMoney(data.rewardsDue)} onClick={() => navigate('/rewards')} accent="brand" />
        </div>
      )}
    </div>
  )
}
