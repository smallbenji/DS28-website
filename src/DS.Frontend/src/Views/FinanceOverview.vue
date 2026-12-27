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
                    <p class="mt-1 text-muted">Budget, forventede indtægter og realiserede beløb for lejren.</p>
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
                                <div v-for="line in summary.lines" :key="line.label" class="flex justify-between gap-3">
                                    <dt class="text-muted">{{ line.label }}</dt>
                                    <dd class="text-right font-medium tabular-nums">
                                        {{ formatAmount(line.value) || line.missing }}
                                        <span v-if="line.value === null && !line.missing" class="sr-only">Ikke udfyldt</span>
                                        <span v-if="line.note" class="block text-xs font-normal text-muted">{{ line.note }}</span>
                                    </dd>
                                </div>
                            </dl>
                        </UCard>
                    </div>

                    <p class="text-sm text-muted">
                        Summer omfatter kun udfyldte beløb. Resultatet vises, når der er beløb på både indtægter og udgifter.
                        Reserveret er afgivne materialebestillinger, som ikke er bogført. Disponibelt er budget minus reserveret og realiseret.
                        <template v-if="overview.paymentUnknown">
                            Forventet deltagerbetaling følger tilmeldingen og er ikke modtagne penge. Modtaget er ukendt, indtil betalingerne kan bekræftes.
                        </template>
                    </p>

                    <UAlert
                        v-if="participantPaymentWarning"
                        color="warning"
                        variant="subtle"
                        icon="i-lucide-triangle-alert"
                        title="Deltagerbetalingen er ikke endelig"
                        :description="participantPaymentWarning"
                    >
                        <template #actions>
                            <UButton label="Se faktureringen" color="warning" variant="subtle" to="/finance/billing" />
                        </template>
                    </UAlert>

                    <section v-for="section in sections" :key="section.kind" class="min-w-0">
                        <UCard :ui="{ body: 'p-0 sm:p-0' }">
                            <template #header>
                                <h2 class="font-semibold text-highlighted">{{ section.title }}</h2>
                            </template>

                            <UTable v-if="section.rows.length" :data="section.rows" :columns="section.columns" :get-row-id="getRowId">
                                <template #name-cell="{ row }">
                                    <div
                                        :style="{ paddingInlineStart: `${Math.min(row.original.depth, 6) * 0.75}rem` }"
                                        class="flex min-w-32 items-center gap-2 whitespace-normal"
                                        :class="row.original.category ? 'font-semibold text-highlighted' : 'text-default'"
                                    >
                                        <UIcon v-if="row.original.category" name="i-lucide-folder" class="size-4 shrink-0 text-muted" />
                                        <div class="flex flex-col gap-1">
                                            <span>{{ row.original.name }}</span>
                                            <div v-if="row.original.reservation" class="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
                                                <ULink :to="`/material/orders?entry=${row.original.entryId}`" class="inline-flex items-center gap-1 text-muted hover:text-default">
                                                    <UIcon name="i-lucide-shopping-cart" class="size-3.5" />
                                                    {{ row.original.reservation.orderCount === 1 ? "1 bestilling" : `${row.original.reservation.orderCount} bestillinger` }}
                                                </ULink>
                                                <UBadge v-if="row.original.reservation.hasMissingPrice" color="warning" variant="subtle" size="sm" label="Vare uden pris" />
                                            </div>
                                            <div v-if="row.original.participantPayment" class="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
                                                <ULink to="/finance/billing" class="inline-flex items-center gap-1 text-muted hover:text-default">
                                                    <UIcon name="i-lucide-calculator" class="size-3.5" />
                                                    Beregnet ud fra tilmeldingen
                                                </ULink>
                                                <UBadge
                                                    v-if="row.original.participantPayment.scoutsWithoutDays > 0"
                                                    color="warning"
                                                    variant="subtle"
                                                    size="sm"
                                                    icon="i-lucide-calendar-x"
                                                    :label="missingDaysLabel(row.original.participantPayment.scoutsWithoutDays)"
                                                />
                                                <UBadge
                                                    v-if="row.original.participantPayment.isMissingPrice"
                                                    color="warning"
                                                    variant="subtle"
                                                    size="sm"
                                                    label="Ufuldstændig, ikke alle priser er fastsat"
                                                />
                                            </div>
                                        </div>
                                    </div>
                                </template>
                                <template #budget-cell="{ row }">
                                    <span :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.budget) }}
                                    </span>
                                    <span v-if="row.original.budget === null" class="sr-only">Ikke udfyldt</span>
                                </template>
                                <template #expected-cell="{ row }">
                                    <span :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.expected) }}
                                    </span>
                                    <span v-if="row.original.expected === null" class="sr-only">Ikke udfyldt</span>
                                </template>
                                <template #reserved-cell="{ row }">
                                    <span :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.reserved) }}
                                    </span>
                                </template>
                                <template #available-cell="{ row }">
                                    <span :class="[{ 'font-semibold': row.original.category }, availableClass(row.original)]">
                                        {{ formatAmount(availableAmount(row.original)) }}
                                    </span>
                                    <span v-if="row.original.budget === null" class="sr-only">Budget ikke udfyldt</span>
                                </template>
                                <template #actual-cell="{ row }">
                                    <span v-if="row.original.participantPayment && row.original.actual === null" class="text-muted">Ukendt</span>
                                    <span v-else :class="{ 'font-semibold text-highlighted': row.original.category }">
                                        {{ formatAmount(row.original.actual) }}
                                    </span>
                                    <span v-if="row.original.actual === null && !row.original.participantPayment" class="sr-only">Ikke udfyldt</span>
                                </template>
                            </UTable>

                            <p v-else class="p-4 text-sm text-muted">Der er ingen kategorier her endnu.</p>
                        </UCard>
                    </section>

                    <UCard v-if="canAddParticipantPayment">
                        <template #header>
                            <h2 class="font-semibold text-highlighted">Deltagerbetaling</h2>
                            <p class="text-sm text-muted">
                                Tilføj en post under indtægter, hvor forventet indtægt beregnes ud fra tilmeldingen og deltagerpriserne. Budgettet tastes som på andre poster.
                            </p>
                        </template>

                        <form class="flex flex-wrap items-end gap-3" @submit.prevent="addParticipantPayment">
                            <UFormField label="Kategori under indtægter" class="min-w-64 flex-1">
                                <USelect v-model="participantPaymentCategoryId" :items="incomeCategoryItems" placeholder="Vælg kategori" class="w-full" />
                            </UFormField>
                            <UButton
                                type="submit"
                                icon="i-lucide-plus"
                                label="Tilføj deltagerbetaling"
                                :loading="adding"
                                :disabled="participantPaymentCategoryId === undefined"
                            />
                        </form>
                    </UCard>
                </template>

                <ParticipantPrices :can-edit="canManage" @saved="refresh" />
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type { TableColumn } from "@nuxt/ui";
import FinanceTreeService, { type FinanceCategoryDto, type FinanceTreeDto } from "@/Services/FinanceTreeService";
import { availableAmount, financeOverview, type FinanceOverviewRow } from "@/lib/financeOverview";
import { getErrorMessage } from "@/lib/api";
import { usePermissions } from "@/lib/permissions";
import { useNotify } from "@/lib/notify";
import { AppRole } from "@/lib/roles";
import ParticipantPrices from "@/Components/ParticipantPrices.vue";

interface SummaryLine {
    label: string;
    value: number | null;
    missing?: string;
    note?: string;
}

const service = new FinanceTreeService();
const { hasAppRole } = usePermissions();
const notify = useNotify();
const canManage = computed(() => hasAppRole(AppRole.FinanceManage));
const loading = ref(true);
const adding = ref(false);
const participantPaymentCategoryId = ref<number | undefined>();
const error = ref("");
const tree = ref<FinanceTreeDto | null>(null);
const overview = computed(() => financeOverview(tree.value ?? { categories: [], entries: [] }));
const sections = computed(() => [
    { ...overview.value.income, title: "Indtægter", columns: incomeColumns },
    { ...overview.value.expense, title: "Udgifter", columns: expenseColumns }
]);
const summaries = computed<{ label: string; icon: string; lines: SummaryLine[] }[]>(() => {
    const { income, expense, result, paymentUnknown } = overview.value;
    const unknown = paymentUnknown ? "Ukendt" : undefined;

    return [
        {
            label: "Indtægter i alt",
            icon: "i-lucide-arrow-down-left",
            lines: [
                { label: "Budget", value: income.budget },
                { label: "Forventet", value: income.expected },
                { label: "Modtaget", value: income.actual, missing: unknown, note: paymentUnknown && income.actual !== null ? "Uden deltagerbetaling" : undefined }
            ]
        },
        {
            label: "Udgifter i alt",
            icon: "i-lucide-arrow-up-right",
            lines: [
                { label: "Budget", value: expense.budget },
                { label: "Reserveret", value: expense.reserved },
                { label: "Realiseret", value: expense.actual },
                { label: "Disponibelt", value: availableAmount(expense) }
            ]
        },
        {
            label: "Resultat",
            icon: "i-lucide-calculator",
            lines: [
                { label: "Budget", value: result.budget },
                { label: "Realiseret", value: result.actual, missing: unknown }
            ]
        }
    ];
});

const participantPaymentWarning = computed(() => {
    const participantPayment = overview.value.participantPaymentEntry?.participantPayment;
    if (!participantPayment) return "";

    const reasons: string[] = [];
    if (participantPayment.isMissingPrice) reasons.push("Ikke alle deltagerpriser er fastsat, så kun det kendte beløb er regnet med.");
    if (participantPayment.scoutsWithoutDays > 0) {
        reasons.push(`${missingDaysLabel(participantPayment.scoutsWithoutDays)} og tæller ikke med.`);
    }

    return reasons.join(" ");
});
const incomeCategoryItems = computed(() => {
    const categories = tree.value?.categories ?? [];
    const byId = new Map(categories.map(category => [category.id, category]));

    function path(category: FinanceCategoryDto): string {
        const parent = category.parentId === null ? undefined : byId.get(category.parentId);
        return parent ? `${path(parent)} / ${category.name}` : category.name;
    }

    return categories
        .filter(category => category.kind === "Income")
        .map(category => ({ label: path(category), value: category.id }))
        .sort((a, b) => a.label.localeCompare(b.label, "da-DK"));
});
const canAddParticipantPayment = computed(() =>
    canManage.value && !overview.value.participantPaymentEntry && incomeCategoryItems.value.length > 0);

const amountColumn = { class: { th: "text-right", td: "text-right tabular-nums" } };
const nameColumn: TableColumn<FinanceOverviewRow> = { accessorKey: "name", header: "Kategori eller post" };
const budgetColumn: TableColumn<FinanceOverviewRow> = { accessorKey: "budget", header: "Budget", meta: amountColumn };
const incomeColumns: TableColumn<FinanceOverviewRow>[] = [
    nameColumn,
    budgetColumn,
    { accessorKey: "expected", header: "Forventet", meta: amountColumn },
    { accessorKey: "actual", header: "Modtaget", meta: amountColumn }
];
const expenseColumns: TableColumn<FinanceOverviewRow>[] = [
    nameColumn,
    budgetColumn,
    { accessorKey: "reserved", header: "Reserveret", meta: amountColumn },
    { accessorKey: "actual", header: "Realiseret", meta: amountColumn },
    { id: "available", header: "Disponibelt", meta: amountColumn }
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

function availableClass(row: FinanceOverviewRow): string {
    const available = availableAmount(row);
    if (available !== null && available < 0) return "text-error";

    return row.category ? "text-highlighted" : "";
}

function missingDaysLabel(count: number): string {
    return count === 1 ? "1 spejder mangler dage" : `${count} spejdere mangler dage`;
}

async function refresh() {
    error.value = "";
    try {
        tree.value = await service.getTree();
    } catch (e) {
        error.value = getErrorMessage(e, "Prøv igen om lidt.");
    }
}

async function load() {
    loading.value = true;
    await refresh();
    loading.value = false;
}

async function addParticipantPayment() {
    if (participantPaymentCategoryId.value === undefined) return;

    adding.value = true;
    try {
        await service.createEntry({
            categoryId: participantPaymentCategoryId.value,
            name: "Deltagerbetaling",
            budgetDkk: null,
            actualDkk: null,
            isParticipantPayment: true
        });
        notify.success("Deltagerbetaling er tilføjet under indtægter.");
        participantPaymentCategoryId.value = undefined;
        await refresh();
    } catch (e) {
        notify.error(getErrorMessage(e, "Deltagerbetaling kunne ikke tilføjes."));
    } finally {
        adding.value = false;
    }
}

onMounted(load);
</script>
