"use client";
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
} from "recharts";
import type { Activity, Holding } from "@/lib/types";
import { money } from "@/lib/utils";
import { Empty } from "./common";
const colors = [
  "#86efb3",
  "#8f9cf9",
  "#72cbe8",
  "#e9c584",
  "#d39fe8",
  "#f59b9b",
];
const tooltipStyle = {
  background: "#19232d",
  border: "1px solid #33404b",
  borderRadius: 10,
  color: "#eef2f5",
};
export function ActivityChart({ data }: { data: Activity[] }) {
  return !data.length ? (
    <Empty
      title="Your activity, in perspective"
      description="Daily buy and sell volume will appear after your first trade."
    />
  ) : (
    <div className="chart">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart
          data={data}
          margin={{ top: 15, right: 8, bottom: 0, left: 8 }}
        >
          <CartesianGrid
            vertical={false}
            stroke="#26323d"
            strokeDasharray="3 5"
          />
          <XAxis
            dataKey="date"
            tickFormatter={(x) =>
              new Date(x).toLocaleDateString("en-US", {
                month: "short",
                day: "numeric",
              })
            }
            stroke="#8895a3"
            tickLine={false}
            axisLine={false}
            fontSize={12}
          />
          <YAxis
            tickFormatter={(x) => `$${x >= 1000 ? `${x / 1000}k` : x}`}
            stroke="#8895a3"
            tickLine={false}
            axisLine={false}
            fontSize={12}
          />
          <Tooltip
            contentStyle={tooltipStyle}
            formatter={(value) => money(Number(value))}
            labelFormatter={(value) =>
              new Date(String(value)).toLocaleDateString()
            }
          />
          <Bar
            dataKey="buyVolume"
            name="Buy volume"
            fill={colors[0]}
            radius={[4, 4, 0, 0]}
            maxBarSize={35}
          />
          <Bar
            dataKey="sellVolume"
            name="Sell volume"
            fill={colors[1]}
            radius={[4, 4, 0, 0]}
            maxBarSize={35}
          />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
export function AllocationChart({ holdings }: { holdings: Holding[] }) {
  const total = holdings.reduce((sum, x) => sum + x.value, 0);
  return !holdings.length ? (
    <Empty
      title="Find your balance"
      description="Your portfolio allocation will appear here as you invest."
    />
  ) : (
    <div className="allocation">
      <div className="donut">
        <ResponsiveContainer width="100%" height={190}>
          <PieChart>
            <Pie
              data={holdings}
              dataKey="value"
              nameKey="symbol"
              innerRadius={63}
              outerRadius={83}
              paddingAngle={4}
              stroke="none"
            >
              {holdings.map((x, i) => (
                <Cell key={x.assetId} fill={colors[i % colors.length]} />
              ))}
            </Pie>
            <Tooltip
              contentStyle={tooltipStyle}
              formatter={(value) => money(Number(value))}
            />
          </PieChart>
        </ResponsiveContainer>
        <div className="donut-label">
          <strong>{holdings.length}</strong>
          <span>assets</span>
        </div>
      </div>
      <div className="allocation-legend">
        {holdings.map((x, i) => (
          <div key={x.assetId}>
            <span>
              <i style={{ background: colors[i % colors.length] }} />
              {x.symbol}
            </span>
            <strong>{((x.value / total) * 100).toFixed(1)}%</strong>
          </div>
        ))}
      </div>
    </div>
  );
}
