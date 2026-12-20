<template>
    <UDashboardPanel id="finance">
        <template #header>
            <UDashboardNavbar title="Økonomi">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-5xl flex-col gap-6">
                <div>
                    <h1 class="text-2xl font-semibold text-highlighted">Økonomioverblik</h1>
                    <p class="mt-1 text-muted">Budget og realiserede beløb for lejren.</p>
                </div>

                <div v-if="loading" aria-busy="true" class="grid gap-4 sm:grid-cols-3">
                    <USkeleton v-for="index in 3" :key="index" class="h-28" />
                </div>

                <UAlert
                    v-else-if="error"
                    color="error"
                    variant="subtle"
                    icon="i-lucide-circle-alert"
                    title="Økonomioverblikket kunne ikke hentes"
                    :description="error"
                >
                    <template #actions>
                        <UButton label="Prøv igen" color="error" variant="subtle" @click="load" />
                    </template>
                </UAlert>

                <UEmpty
                    v-else-if="!tree?.categories.length"
                    icon="i-lucide-calculator"
                    title="Der er ingen budgetkategorier endnu"
                    description="Indtægter, udgifter og resultat vises her, når en kategori er oprettet."
                />

                <template v-else>
                    <div class="grid gap-4 sm:grid-cols-3">
                        <UCard v-for="summary in summaries" :key="summary.label">
                            <h2 class="flex items-center gap-2 font-semibold text-highlighted">
                                <UIcon :name="summary.icon" class="size-4 text-muted" />
                                {{ summary.label }}
                            </h2>
                            <dl class="mt-3 space-y-1.5 text-sm">
                                <div class="flex justify-between gap-3">
                                    <dt class="text-muted">Budget</dt>
                                    <dd class="font-medium tabular-nums">
                                        {{ formatAmount(summary.budget) }}
                                        <span v-if="summary.budget === null" class="sr-only">Ikke udfyldt</span>
                                    </dd>
                                </div>
                                <div class="flex justify-between gap-3">
                                    <dt class="text-muted">Realiseret</dt>
                                    <dd class="font-medium tabular-nums">
                                        {{ formatAmount(summary.actual) }}
                                        <span v-if="summary.actual === null" class="sr-only">Ikke udfyldt</span>
                                    </dd>
                                </div>
                            </dl>
                        </UCard>
                    </div>

                    <p class="text-sm text-muted">
                        Summer omfatter kun udfyldte beløb. Resultatet vises, når der er beløb på både indtægter og udgifter.
                    </p>

                    <section v-for="section in sections" :key="section.kind" class="min-w-0">
                        <UCard :ui="{ body: 'p-0 sm:p-0' }">
                            <template #header>
                                <h2 class="font-semibold text-highlighted">{{ section.title }}</h2>
                            </template>

                            <UTable v-if="section.rows.length" :data="section.rows" :columns="columns" :get-row-id="getRowId">
                                <template #name-cell="{ row }">
                                    <div
                                        :style="{ paddingInlineStart: `${Math.min(row.original.depth, 6) * 0.75}rem` }"
                                        class="flex min-w-32 items-center gap-2 whitespace-normal"
                                        :class="row.original.category ? 'font-semibold text-highlighted' : 'text-default'"
                                    >
                                        <UIcon v-if="row.original.category" name="i-lucide-folder" class="size-4 shrink-0 text-muted" />
                                        <span>{{ row.original.name }}</span>
                                    </div>
                                </template>
                                <template #budget-cell="{ row }">
                                    <span :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.budget) }}
                                    </span>
                                    <span v-if="row.original.budget === null" class="sr-only">Ikke udfyldt</span>
                                </template>
                                <template #actual-cell="{ row }">
                                    <span :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.actual) }}
                                    </span>
                                    <span v-if="row.original.actual === null" class="sr-only">Ikke udfyldt</span>
                                </template>
                            </UTable>

                            <p v-else class="p-4 text-sm text-muted">Der er ingen kategorier her endnu.</p>
                        </UCard>
                    </section>
                </template>

                <ParticipantPrices :can-edit="hasAppRole(AppRole.FinanceManage)" />
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type { TableColumn } from "@nuxt/ui";
import FinanceTreeService, { type FinanceTreeDto } from "@/Services/FinanceTreeService";
import { financeOverview, type FinanceOverviewRow } from "@/lib/financeOverview";
import { getErrorMessage } from "@/lib/api";
import { usePermissions } from "@/lib/permissions";
import { AppRole } from "@/lib/roles";
import ParticipantPrices from "@/Components/ParticipantPrices.vue";

const service = new FinanceTreeService();
const { hasAppRole } = usePermissions();
const loading = ref(true);
const error = ref("");
const tree = ref<FinanceTreeDto | null>(null);
const overview = computed(() => financeOverview(tree.value ?? { categories: [], entries: [] }));
const sections = computed(() => [
    { ...overview.value.income, title: "Indtægter" },
    { ...overview.value.expense, title: "Udgifter" }
]);
const summaries = computed(() => [
    { ...overview.value.income, label: "Indtægter i alt", icon: "i-lucide-arrow-down-left" },
    { ...overview.value.expense, label: "Udgifter i alt", icon: "i-lucide-arrow-up-right" },
    { ...overview.value.result, label: "Resultat", icon: "i-lucide-calculator" }
]);

const amountColumn = { class: { th: "text-right", td: "text-right tabular-nums" } };
const columns: TableColumn<FinanceOverviewRow>[] = [
    { accessorKey: "name", header: "Kategori eller post" },
    { accessorKey: "budget", header: "Budget", meta: amountColumn },
    { accessorKey: "actual", header: "Realiseret", meta: amountColumn }
];
const currency = new Intl.NumberFormat("da-DK", {
    style: "currency",
    currency: "DKK",
    minimumFractionDigits: 0,
    maximumFractionDigits: 2
});

function getRowId(row: FinanceOverviewRow): string {
    return row.key;
}

function formatAmount(value: number | null): string {
    return value === null ? "" : currency.format(value / 100);
}

async function load() {
    loading.value = true;
    error.value = "";
    try {
        tree.value = await service.getTree();
    } catch (e) {
        error.value = getErrorMessage(e, "Prøv igen om lidt.");
    } finally {
        loading.value = false;
    }
}

onMounted(load);
</script>
