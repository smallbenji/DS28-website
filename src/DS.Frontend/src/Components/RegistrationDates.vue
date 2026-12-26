<template>
    <UCard :ui="{ body: 'p-0 sm:p-0' }">
        <template #header>
            <h2 class="font-semibold text-highlighted">Tilmeldingens datoer</h2>
            <p class="text-sm text-muted">Datoerne vises på hjemmesiden. De åbner og lukker ikke tilmeldingen, det gør kontakterne ovenfor.</p>
        </template>

        <div v-if="loading" class="flex flex-col gap-3 p-4 sm:p-6">
            <USkeleton v-for="index in 5" :key="index" class="h-10" />
        </div>

        <UAlert
            v-else-if="loadFailed"
            class="m-4 sm:m-6"
            color="error"
            variant="subtle"
            icon="i-lucide-circle-alert"
            title="Datoerne kunne ikke hentes."
            :actions="[{ label: 'Prøv igen', color: 'error', variant: 'outline', onClick: load }]"
        />

        <form v-else id="registration-dates" class="divide-y divide-default" @submit.prevent="save">
            <fieldset v-for="phase in phases" :key="phase.label" class="flex flex-wrap items-end justify-between gap-3 px-4 py-4 sm:px-6">
                <legend class="sr-only">{{ phase.label }}</legend>
                <p aria-hidden="true" class="pb-1.5 font-medium text-highlighted">{{ phase.label }}</p>
                <div class="flex flex-wrap gap-2">
                    <UFormField v-for="field in phase.fields" :key="field.key" :label="field.label">
                        <UInput v-model="dates[field.key]" type="date" :disabled="saving" class="w-40" />
                    </UFormField>
                </div>
            </fieldset>
        </form>

        <template v-if="!loading && !loadFailed" #footer>
            <div class="flex flex-wrap items-center justify-between gap-2">
                <p class="text-sm" :class="error ? 'text-error' : 'text-muted'" role="status">{{ error || "Tomme felter vises som ikke fastsat." }}</p>
                <UButton type="submit" form="registration-dates" icon="i-lucide-save" label="Gem datoer" :loading="saving" />
            </div>
        </template>
    </UCard>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import RegistrationSettingsService, { type RegistrationDates } from "@/Services/RegistrationSettingsService";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";

type DateKey = keyof RegistrationDates;

const service = new RegistrationSettingsService();
const notify = useNotify();

function period(label: string, opens: DateKey, closes: DateKey) {
    return {
        label,
        fields: [
            { key: opens, label: "Åbner" },
            { key: closes, label: "Lukker" }
        ]
    };
}

const phases: { label: string; fields: { key: DateKey; label: string }[] }[] = [
    period("Forhåndstilmelding", "preSignupOpensOn", "preSignupClosesOn"),
    period("Endelig tilmelding", "signupOpensOn", "signupClosesOn"),
    period("Aktivitetsønskerunde", "activityWishRoundOpensOn", "activityWishRoundClosesOn"),
    period("Endelig aktivitetstilmelding", "activitySignupOpensOn", "activitySignupClosesOn"),
    { label: "Betaling", fields: [{ key: "paymentDueOn", label: "Frist" }] }
];

const keys = phases.flatMap((phase) => phase.fields.map((field) => field.key));

const dates = ref<Record<DateKey, string>>(toForm());
const loading = ref(true);
const loadFailed = ref(false);
const saving = ref(false);
const error = ref("");

function toForm(source?: RegistrationDates): Record<DateKey, string> {
    return Object.fromEntries(keys.map((key) => [key, source?.[key] ?? ""])) as Record<DateKey, string>;
}

function toRequest(form: Record<DateKey, string>): RegistrationDates {
    return Object.fromEntries(keys.map((key) => [key, form[key] || null])) as unknown as RegistrationDates;
}

async function load() {
    loading.value = true;
    loadFailed.value = false;
    try {
        dates.value = toForm(await service.getDates());
    } catch {
        loadFailed.value = true;
    } finally {
        loading.value = false;
    }
}

async function save() {
    if (saving.value) return;

    saving.value = true;
    error.value = "";
    try {
        dates.value = toForm(await service.updateDates(toRequest(dates.value)));
        notify.success("Datoerne er gemt.");
    } catch (cause) {
        error.value = getErrorMessage(cause, "Datoerne kunne ikke gemmes.");
    } finally {
        saving.value = false;
    }
}

onMounted(load);
</script>
