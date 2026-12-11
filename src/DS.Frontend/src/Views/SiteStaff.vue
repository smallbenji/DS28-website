<template>
    <UDashboardPanel id="site-staff">
        <template #header>
            <UDashboardNavbar title="Stabsliste">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-4xl flex-col gap-4">
                <p class="text-sm text-muted">
                    Vælg, hvem fra organisationsdiagrammet der vises på Mød staben på hjemmesiden. Udvalget er den nærmeste stilling, der er markeret som udvalg under Organisation.
                    Personlige assistenter og systemstillingen kan ikke komme på listen.
                </p>

                <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" :actions="[{ label: 'Prøv igen', color: 'error', variant: 'outline', onClick: load }]" />

                <div v-if="loading" class="flex flex-col gap-3">
                    <USkeleton v-for="index in 4" :key="index" class="h-16" />
                </div>

                <p v-else-if="!error && candidates.length === 0" class="py-6 text-center text-muted">Ingen brugere har en stilling, der kan stå på stabslisten.</p>

                <UCard v-for="candidate in candidates" v-else :key="candidate.userId" :ui="{ body: 'p-4 sm:p-4' }">
                    <div class="flex flex-col gap-4">
                        <div class="flex items-center gap-3">
                            <UserAvatar :user="candidate" size="lg" />
                            <div class="min-w-0 flex-1">
                                <p class="font-medium text-highlighted">{{ candidate.firstName }} {{ candidate.lastName }}</p>
                                <p class="truncate text-sm text-muted">
                                    {{ candidate.positionTitle ?? "Ingen stilling" }}
                                    <template v-if="candidate.areaName"> · {{ candidate.areaName }}</template>
                                    <UBadge v-else-if="candidate.positionTitle" label="Intet udvalg" color="warning" variant="subtle" size="sm" class="ml-1" />
                                </p>
                            </div>
                            <USwitch
                                :model-value="forms[candidate.userId]!.listed"
                                label="Med på stabslisten"
                                :disabled="busy === candidate.userId || (!candidate.positionTitle && !candidate.isListed)"
                                @update:model-value="(value: boolean) => toggle(candidate, value)"
                            />
                        </div>

                        <form v-if="forms[candidate.userId]!.listed" class="grid gap-3 sm:grid-cols-[1fr_12rem_8rem_auto] sm:items-end" @submit.prevent="save(candidate)">
                            <UFormField label="Titel">
                                <UInput v-model="forms[candidate.userId]!.title" :placeholder="candidate.positionTitle ?? ''" :maxlength="200" class="w-full" />
                            </UFormField>
                            <UFormField label="Distrikt">
                                <USelect v-model="forms[candidate.userId]!.district" :items="districtItems(candidate)" class="w-full" />
                            </UFormField>
                            <UFormField label="Rækkefølge">
                                <UInputNumber v-model="forms[candidate.userId]!.sortOrder" :min="0" class="w-full" />
                            </UFormField>
                            <UButton type="submit" label="Gem" :loading="busy === candidate.userId" :disabled="busy != null" />
                        </form>
                    </div>
                </UCard>
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import SiteStaffService, { type SiteStaffCandidate } from "@/Services/SiteStaffService";
import UserAvatar from "@/Components/User/UserAvatar.vue";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";
import { District, DistrictLabels } from "@/types";

interface StaffForm {
    listed: boolean;
    title: string;
    district: string;
    sortOrder: number;
}

const groupDistrictValue = "group";

const service = new SiteStaffService();
const notify = useNotify();

const candidates = ref<SiteStaffCandidate[]>([]);
const forms = reactive<Record<string, StaffForm>>({});
const loading = ref(true);
const error = ref("");
const busy = ref<string | null>(null);

function districtItems(candidate: SiteStaffCandidate) {
    const fromGroup = candidate.groupDistrict ? `Fra gruppen (${DistrictLabels[candidate.groupDistrict]})` : "Ikke angivet";

    return [
        { label: fromGroup, value: groupDistrictValue },
        ...Object.values(District).map((district) => ({ label: DistrictLabels[district], value: district }))
    ];
}

function fillForm(candidate: SiteStaffCandidate) {
    forms[candidate.userId] = {
        listed: candidate.isListed,
        title: candidate.title ?? "",
        district: candidate.district ?? groupDistrictValue,
        sortOrder: candidate.sortOrder
    };
}

async function load() {
    loading.value = true;
    error.value = "";
    try {
        candidates.value = await service.getCandidates();
        candidates.value.forEach(fillForm);
    } catch (e) {
        error.value = getErrorMessage(e, "Stabslisten kunne ikke hentes.");
    } finally {
        loading.value = false;
    }
}

async function save(candidate: SiteStaffCandidate) {
    const form = forms[candidate.userId]!;
    busy.value = candidate.userId;
    try {
        await service.setMember(candidate.userId, {
            title: form.title.trim() || null,
            district: form.district === groupDistrictValue ? null : form.district as District,
            sortOrder: form.sortOrder
        });
        candidate.isListed = true;
        notify.success(`${candidate.firstName} ${candidate.lastName} er gemt på stabslisten.`);
    } catch (e) {
        notify.error(getErrorMessage(e, "Stabslisten kunne ikke gemmes."));
    } finally {
        busy.value = null;
    }
}

async function toggle(candidate: SiteStaffCandidate, value: boolean) {
    const form = forms[candidate.userId]!;
    if (value) {
        form.listed = true;
        await save(candidate);
        if (!candidate.isListed) form.listed = false;

        return;
    }

    if (!candidate.isListed) {
        form.listed = false;

        return;
    }

    busy.value = candidate.userId;
    try {
        await service.removeMember(candidate.userId);
        candidate.isListed = false;
        fillForm(candidate);
        notify.success(`${candidate.firstName} ${candidate.lastName} er fjernet fra stabslisten.`);
    } catch (e) {
        notify.error(getErrorMessage(e, "Personen kunne ikke fjernes fra stabslisten."));
    } finally {
        busy.value = null;
    }
}

onMounted(load);
</script>
