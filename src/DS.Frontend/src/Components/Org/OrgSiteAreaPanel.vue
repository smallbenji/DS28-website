<template>
    <div class="flex flex-col gap-4">
        <div v-if="loading" class="flex justify-center py-6">
            <UIcon name="i-lucide-loader-circle" class="size-5 animate-spin text-muted" />
        </div>

        <template v-else>
            <USwitch
                v-model="isArea"
                label="Udvalg på hjemmesiden"
                description="Stillingen og dens understillinger vises som et udvalg på Mød staben."
                :disabled="busy"
            />

            <form v-if="isArea" class="flex flex-col gap-3" @submit.prevent="save">
                <UFormField label="Navn på hjemmesiden" required>
                    <UInput v-model="form.publicName" class="w-full" :maxlength="200" />
                </UFormField>
                <UFormField label="Rækkefølge" description="Lavest tal står først.">
                    <UInputNumber v-model="form.sortOrder" :min="0" class="w-full" />
                </UFormField>
                <UFormField label="Ledige pladser" description="Vises som en wanted-plakat. Lad feltet stå tomt, hvis der ikke søges nogen.">
                    <UInputNumber v-model="openSpotsValue" :min="1" :max="99" class="w-full" placeholder="Ingen" />
                </UFormField>
                <UFormField label="Logo">
                    <div class="flex items-center gap-3">
                        <img v-if="form.logoPublicId" :src="sitePageService.publicImageUrl(form.logoPublicId)" alt="" class="size-16 rounded-full object-contain ring ring-default">
                        <UButton color="neutral" variant="outline" size="sm" icon="i-lucide-upload" :label="form.logoPublicId ? 'Skift logo' : 'Upload logo'" :loading="uploading" @click="logoInput?.click()" />
                        <UButton v-if="form.logoPublicId" color="error" variant="ghost" size="sm" label="Fjern" @click="removeLogo" />
                        <input ref="logoInput" type="file" accept="image/*" class="hidden" @change="onLogoSelected">
                    </div>
                </UFormField>
                <div class="flex justify-end">
                    <UButton type="submit" label="Gem" :loading="busy" :disabled="busy || uploading || !form.publicName.trim()" />
                </div>
            </form>
        </template>
    </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, useTemplateRef, watch } from "vue";
import SiteStaffAreaService, { type SiteStaffArea } from "@/Services/SiteStaffAreaService";
import SitePageService from "@/Services/SitePageService";
import FileService from "@/Services/FileService";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";

const props = defineProps<{
    positionId: number;
    positionTitle: string;
}>();

const service = new SiteStaffAreaService();
const sitePageService = new SitePageService();
const fileService = new FileService();
const notify = useNotify();
const logoInput = useTemplateRef<HTMLInputElement>("logoInput");

const loading = ref(true);
const busy = ref(false);
const uploading = ref(false);
const saved = ref<SiteStaffArea | null>(null);
const isArea = ref(false);
const form = reactive({
    publicName: "",
    sortOrder: 0,
    logoFileId: null as number | null,
    logoPublicId: null as string | null,
    openSpots: null as number | null
});

const openSpotsValue = computed({
    get: () => form.openSpots ?? undefined,
    set: (value: number | null | undefined) => { form.openSpots = value ?? null; }
});

function fillForm(area: SiteStaffArea | null) {
    form.publicName = area?.publicName ?? props.positionTitle;
    form.sortOrder = area?.sortOrder ?? 0;
    form.logoFileId = area?.logoFileId ?? null;
    form.logoPublicId = area?.logoPublicId ?? null;
    form.openSpots = area?.openSpots ?? null;
}

async function load() {
    loading.value = true;
    try {
        const areas = await service.getAreas();
        saved.value = areas.find((area) => area.positionId === props.positionId) ?? null;
        isArea.value = saved.value !== null;
        fillForm(saved.value);
    } catch (e) {
        notify.error(getErrorMessage(e, "Udvalgene kunne ikke hentes."));
    } finally {
        loading.value = false;
    }
}

watch(() => props.positionId, load, { immediate: true });

watch(isArea, async (value) => {
    if (loading.value || value || saved.value === null) return;

    busy.value = true;
    try {
        await service.removeArea(props.positionId);
        saved.value = null;
        fillForm(null);
        notify.success("Stillingen er ikke længere et udvalg på hjemmesiden.");
    } catch (e) {
        isArea.value = true;
        notify.error(getErrorMessage(e, "Udvalget kunne ikke fjernes."));
    } finally {
        busy.value = false;
    }
});

async function save() {
    busy.value = true;
    try {
        saved.value = await service.setArea(props.positionId, {
            publicName: form.publicName.trim(),
            sortOrder: form.sortOrder,
            logoFileId: form.logoFileId,
            openSpots: form.openSpots
        });
        fillForm(saved.value);
        notify.success("Udvalget er gemt.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Udvalget kunne ikke gemmes."));
    } finally {
        busy.value = false;
    }
}

async function onLogoSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = "";
    if (!file) return;

    uploading.value = true;
    try {
        const stored = await sitePageService.uploadImage(file);
        await fileService.waitUntilReady(stored.publicId);
        form.logoFileId = stored.id;
        form.logoPublicId = stored.publicId;
    } catch (e) {
        notify.error(getErrorMessage(e, "Logoet kunne ikke uploades."));
    } finally {
        uploading.value = false;
    }
}

function removeLogo() {
    form.logoFileId = null;
    form.logoPublicId = null;
}
</script>
