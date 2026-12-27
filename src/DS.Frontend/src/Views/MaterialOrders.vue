<template>
    <UDashboardPanel id="material-orders">
        <template #header>
            <UDashboardNavbar title="Materialebestillinger">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
                <template #right>
                    <UButton v-if="canManage && options" icon="i-lucide-plus" label="Ny bestilling" @click="openEditor(null)" />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-6xl flex-col gap-6">
                <div>
                    <h1 class="text-2xl font-semibold text-highlighted">Materialebestillinger</h1>
                    <p class="mt-1 text-muted">
                        En afgivet bestilling reserverer beløbet på sin budgetpost. Kladder påvirker ikke budgettet, og en annullering frigiver beløbet. Reserveret er ikke bogført.
                    </p>
                </div>

                <div v-if="loading" aria-busy="true" class="flex flex-col gap-3">
                    <USkeleton v-for="index in 3" :key="index" class="h-16" />
                </div>

                <UAlert v-else-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" title="Bestillingerne kunne ikke hentes" :description="error">
                    <template #actions>
                        <UButton label="Prøv igen" color="error" variant="subtle" @click="load" />
                    </template>
                </UAlert>

                <template v-else>
                    <UAlert
                        v-if="entryFilter !== null"
                        color="neutral"
                        variant="subtle"
                        icon="i-lucide-filter"
                        :title="`Bestillinger på ${filterName}`"
                        :description="`Reserveret i alt: ${formatDkk(reservedTotal)}`"
                    >
                        <template #actions>
                            <UButton label="Vis alle bestillinger" color="neutral" variant="outline" to="/material/orders" />
                        </template>
                    </UAlert>

                    <UEmpty v-if="!visibleOrders.length" icon="i-lucide-package" title="Der er ingen bestillinger her endnu" />

                    <UCard v-else :ui="{ body: 'p-0 sm:p-0' }">
                        <UTable :data="visibleOrders" :columns="columns" :get-row-id="getRowId">
                            <template #order-cell="{ row }">
                                <div class="flex min-w-40 flex-col whitespace-normal">
                                    <span class="font-medium text-highlighted">{{ row.original.materialName }}</span>
                                    <span class="text-xs text-muted">Nr. {{ row.original.id }} · {{ row.original.activityName }}</span>
                                </div>
                            </template>
                            <template #entry-cell="{ row }">
                                <span class="whitespace-normal" :class="{ 'text-muted': !row.original.financeEntryName }">{{ row.original.financeEntryName ?? "Ikke valgt" }}</span>
                            </template>
                            <template #quantity-cell="{ row }">{{ row.original.quantity }} {{ row.original.unit }}</template>
                            <template #amount-cell="{ row }">
                                <div class="flex flex-col items-end gap-1">
                                    <span class="font-medium text-highlighted">{{ row.original.amountDkk === null ? "Ukendt" : formatDkk(row.original.amountDkk) }}</span>
                                    <span v-if="row.original.reservedDkk > 0" class="text-xs text-muted">Reserveret</span>
                                    <UBadge v-if="row.original.unitPriceDkk === 0" color="warning" variant="subtle" size="sm" label="Varen har ingen pris" />
                                </div>
                            </template>
                            <template #state-cell="{ row }">
                                <div class="flex min-w-44 flex-col gap-1 whitespace-normal">
                                    <UBadge :color="stateOf(row.original).color" variant="subtle" :label="stateOf(row.original).label" class="self-start" />
                                    <span class="text-xs text-muted">{{ history(row.original) }}</span>
                                    <span v-if="row.original.cancelReason" class="text-xs text-muted">Begrundelse: {{ row.original.cancelReason }}</span>
                                </div>
                            </template>
                            <template #actions-cell="{ row }">
                                <div v-if="canManage && options && row.original.canChange" class="flex justify-end gap-1">
                                    <UButton
                                        v-if="row.original.state === 'Draft'"
                                        size="xs"
                                        icon="i-lucide-send"
                                        label="Afgiv"
                                        :loading="placingId === row.original.id"
                                        :disabled="row.original.financeEntryId === null || row.original.materialId === null"
                                        @click="place(row.original)"
                                    />
                                    <UButton size="xs" color="neutral" variant="outline" icon="i-lucide-pencil" :aria-label="`Ret bestilling ${row.original.id}`" @click="openEditor(row.original)" />
                                    <UButton size="xs" color="error" variant="subtle" icon="i-lucide-x" :aria-label="`Annullér bestilling ${row.original.id}`" @click="openCancel(row.original)" />
                                </div>
                            </template>
                        </UTable>
                    </UCard>
                </template>

                <MaterialOrderModal v-if="options" v-model:open="editorOpen" :order="selected" :options="options" @saved="refresh" />

                <UModal v-model:open="cancelOpen" :title="`Annullér bestilling ${selected?.id ?? ''}`" description="Et reserveret beløb frigives på budgetposten.">
                    <template #body>
                        <form id="material-order-cancel-form" @submit.prevent="cancel">
                            <UFormField label="Begrundelse" required>
                                <UTextarea v-model="cancelReason" :maxlength="500" class="w-full" autofocus />
                            </UFormField>
                        </form>
                    </template>
                    <template #footer>
                        <div class="flex w-full justify-end gap-2">
                            <UButton color="neutral" variant="outline" label="Behold bestillingen" @click="cancelOpen = false" />
                            <UButton type="submit" form="material-order-cancel-form" color="error" label="Annullér bestillingen" :loading="cancelling" :disabled="!cancelReason.trim()" />
                        </div>
                    </template>
                </UModal>
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import type { TableColumn } from "@nuxt/ui";
import MaterialOrderModal from "@/Components/Finance/MaterialOrderModal.vue";
import MaterialOrderService, { type MaterialOrder, type MaterialOrderOptions, type MaterialOrderState } from "@/Services/MaterialOrderService";
import { getErrorMessage } from "@/lib/api";
import { formatDkk } from "@/lib/currency";
import { useNotify } from "@/lib/notify";
import { usePermissions } from "@/lib/permissions";
import { AppRole } from "@/lib/roles";

const service = new MaterialOrderService();
const route = useRoute();
const notify = useNotify();
const { hasAppRole } = usePermissions();
const canManage = computed(() => hasAppRole(AppRole.MaterialManage));

const orders = ref<MaterialOrder[]>([]);
const options = ref<MaterialOrderOptions | null>(null);
const loading = ref(true);
const error = ref("");
const selected = ref<MaterialOrder | null>(null);
const editorOpen = ref(false);
const cancelOpen = ref(false);
const cancelReason = ref("");
const cancelling = ref(false);
const placingId = ref<number | null>(null);

const entryFilter = computed(() => {
    const id = Number(route.query.entry);

    return Number.isInteger(id) && id > 0 ? id : null;
});
const visibleOrders = computed(() => entryFilter.value === null
    ? orders.value
    : orders.value.filter(order => order.financeEntryId === entryFilter.value));
const filterName = computed(() => visibleOrders.value[0]?.financeEntryName ?? "budgetposten");
const reservedTotal = computed(() => visibleOrders.value.reduce((sum, order) => sum + order.reservedDkk, 0));

const states: Record<MaterialOrderState, { label: string; color: "neutral" | "success" | "error" }> = {
    Draft: { label: "Kladde", color: "neutral" },
    Placed: { label: "Afgivet", color: "success" },
    Cancelled: { label: "Annulleret", color: "error" }
};

function stateOf(order: MaterialOrder) {
    return states[order.state];
}

const amountColumn = { class: { th: "text-right", td: "text-right tabular-nums" } };
const columns: TableColumn<MaterialOrder>[] = [
    { id: "order", header: "Bestilling" },
    { id: "entry", header: "Budgetpost" },
    { id: "quantity", header: "Antal", meta: amountColumn },
    { id: "amount", header: "Beløb", meta: amountColumn },
    { id: "state", header: "Status" },
    { id: "actions", header: "" }
];
const dateTime = new Intl.DateTimeFormat("da-DK", { dateStyle: "medium", timeStyle: "short" });

function getRowId(row: MaterialOrder): string {
    return String(row.id);
}

function history(order: MaterialOrder): string {
    const changed = order.statusChangedAt !== null;
    const name = (changed ? order.statusChangedByName : order.createdByName) || "ukendt bruger";
    const action = changed ? states[order.state].label : "Oprettet";

    return `${action} af ${name} ${dateTime.format(new Date(changed ? order.statusChangedAt! : order.createdAt))}`;
}

function openEditor(order: MaterialOrder | null) {
    selected.value = order;
    editorOpen.value = true;
}

function openCancel(order: MaterialOrder) {
    selected.value = order;
    cancelReason.value = "";
    cancelOpen.value = true;
}

async function refresh() {
    error.value = "";
    try {
        const [loadedOrders, loadedOptions] = await Promise.all([
            service.getOrders(),
            canManage.value ? service.getOptions() : Promise.resolve(null)
        ]);
        orders.value = loadedOrders;
        options.value = loadedOptions;
    } catch (e) {
        error.value = getErrorMessage(e, "Prøv igen om lidt.");
    }
}

async function load() {
    loading.value = true;
    await refresh();
    loading.value = false;
}

async function place(order: MaterialOrder) {
    placingId.value = order.id;
    try {
        await service.place(order.id);
        notify.success("Bestillingen er afgivet, og beløbet er reserveret.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Bestillingen kunne ikke afgives."));
    } finally {
        placingId.value = null;
        await refresh();
    }
}

async function cancel() {
    if (!selected.value || !cancelReason.value.trim() || cancelling.value) return;

    cancelling.value = true;
    try {
        await service.cancel(selected.value.id, cancelReason.value.trim());
        notify.success("Bestillingen er annulleret.");
        cancelOpen.value = false;
    } catch (e) {
        notify.error(getErrorMessage(e, "Bestillingen kunne ikke annulleres."));
    } finally {
        cancelling.value = false;
        await refresh();
    }
}

onMounted(load);
</script>
