import { apiGet, apiPost, apiPut } from "@/lib/api";

export type MaterialOrderState = "Draft" | "Placed" | "Cancelled";

export interface MaterialOrder {
    id: number;
    activityName: string;
    materialId: number | null;
    materialName: string;
    unit: string | null;
    quantity: number;
    unitPriceDkk: number | null;
    amountDkk: number | null;
    reservedDkk: number;
    financeEntryId: number | null;
    financeEntryName: string | null;
    state: MaterialOrderState;
    canChange: boolean;
    cancelReason: string | null;
    createdAt: string;
    createdByName: string | null;
    statusChangedAt: string | null;
    statusChangedByName: string | null;
}

export interface MaterialOrderOptions {
    activities: { id: number; name: string }[];
    materials: { id: number; name: string; unit: string; priceDkk: number }[];
    entries: { id: number; name: string; availableDkk: number | null }[];
}

function toOptionalNumber(value: number | string | null): number | null {
    return value === null ? null : Number(value);
}

function toOrder(order: MaterialOrder): MaterialOrder {
    return {
        ...order,
        id: Number(order.id),
        materialId: toOptionalNumber(order.materialId),
        quantity: Number(order.quantity),
        unitPriceDkk: toOptionalNumber(order.unitPriceDkk),
        amountDkk: toOptionalNumber(order.amountDkk),
        reservedDkk: Number(order.reservedDkk),
        financeEntryId: toOptionalNumber(order.financeEntryId)
    };
}

export default class MaterialOrderService {
    async getOrders(): Promise<MaterialOrder[]> {
        const orders = await apiGet<MaterialOrder[]>("/api/v1/material-orders");

        return orders.map(toOrder);
    }

    async getOptions(): Promise<MaterialOrderOptions> {
        const options = await apiGet<MaterialOrderOptions>("/api/v1/material-orders/options");

        return {
            activities: options.activities.map(activity => ({ ...activity, id: Number(activity.id) })),
            materials: options.materials.map(material => ({ ...material, id: Number(material.id), priceDkk: Number(material.priceDkk) })),
            entries: options.entries.map(entry => ({ ...entry, id: Number(entry.id), availableDkk: toOptionalNumber(entry.availableDkk) }))
        };
    }

    async create(data: { activityId: number; materialId: number; quantity: number; financeEntryId: number | null }): Promise<void> {
        await apiPost("/api/v1/material-orders", data);
    }

    async update(id: number, data: { quantity: number; financeEntryId: number | null }): Promise<void> {
        await apiPut(`/api/v1/material-orders/${id}`, data);
    }

    async place(id: number): Promise<void> {
        await apiPost(`/api/v1/material-orders/${id}/place`);
    }

    async cancel(id: number, reason: string): Promise<void> {
        await apiPost(`/api/v1/material-orders/${id}/cancel`, { reason });
    }
}
