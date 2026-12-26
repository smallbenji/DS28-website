<template>
    <UEditor
        ref="editorRef"
        v-slot="{ editor }"
        v-model="model"
        content-type="html"
        :starter-kit="{ heading: { levels: [2, 3, 4] }, link: { openOnClick: false } }"
        :mention="false"
        :placeholder="placeholder"
        class="w-full rounded-md border border-default"
        :ui="{ content: 'px-4 py-3', base: 'min-h-80 prose-sm' }"
    >
        <UEditorToolbar :editor="editor" :items="toolbarItems" class="sticky top-0 z-10 flex-wrap border-b border-default bg-default px-1 py-1" aria-label="Tekstformatering">
            <template #link>
                <UPopover v-model:open="linkOpen" :content="{ align: 'start' }">
                    <UButton
                        icon="i-lucide-link"
                        color="neutral"
                        variant="ghost"
                        size="sm"
                        aria-label="Link"
                        :active="editor.isActive('link')"
                        active-color="primary"
                        active-variant="soft"
                        @click="openLink(editor)"
                    />
                    <template #content>
                        <form class="flex w-80 flex-col gap-2 p-3" @submit.prevent="applyLink(editor)">
                            <UFormField label="Adresse" :error="linkError || undefined">
                                <UInput v-model="linkHref" placeholder="https:// eller /side" class="w-full" autofocus />
                            </UFormField>
                            <div class="flex justify-end gap-2">
                                <UButton v-if="editor.isActive('link')" color="error" variant="ghost" size="sm" label="Fjern link" @click="removeLink(editor)" />
                                <UButton type="submit" size="sm" label="Gem link" />
                            </div>
                        </form>
                    </template>
                </UPopover>
            </template>
            <template #image>
                <UButton
                    icon="i-lucide-image-plus"
                    color="neutral"
                    variant="ghost"
                    size="sm"
                    aria-label="Indsæt billede"
                    :loading="uploading"
                    @click="fileInput?.click()"
                />
            </template>
        </UEditorToolbar>
    </UEditor>
    <input ref="fileInput" type="file" accept="image/*" class="hidden" @change="onFileSelected">
</template>

<script setup lang="ts">
import { ref, useTemplateRef } from "vue";
import type { Editor } from "@tiptap/vue-3";
import type { EditorToolbarItem } from "@nuxt/ui";
import SitePageService from "@/Services/SitePageService";
import FileService from "@/Services/FileService";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";

withDefaults(defineProps<{ placeholder?: string }>(), { placeholder: "Skriv sidens tekst …" });

const model = defineModel<string>({ required: true });

const service = new SitePageService();
const fileService = new FileService();
const notify = useNotify();

const editorRef = useTemplateRef<{ editor: Editor | undefined }>("editorRef");
const fileInput = useTemplateRef<HTMLInputElement>("fileInput");
const uploading = ref(false);
const linkOpen = ref(false);
const linkHref = ref("");
const linkError = ref("");
const linkRange = ref({ from: 0, to: 0 });

const toolbarItems: EditorToolbarItem[][] = [
    [
        { kind: "heading", level: 2, icon: "i-lucide-heading-2", "aria-label": "Overskrift 2" },
        { kind: "heading", level: 3, icon: "i-lucide-heading-3", "aria-label": "Overskrift 3" },
        { kind: "heading", level: 4, icon: "i-lucide-heading-4", "aria-label": "Overskrift 4" }
    ],
    [
        { kind: "mark", mark: "bold", icon: "i-lucide-bold", "aria-label": "Fed" },
        { kind: "mark", mark: "italic", icon: "i-lucide-italic", "aria-label": "Kursiv" },
        { kind: "mark", mark: "underline", icon: "i-lucide-underline", "aria-label": "Understreget" },
        { slot: "link" }
    ],
    [
        { kind: "bulletList", icon: "i-lucide-list", "aria-label": "Punktliste" },
        { kind: "orderedList", icon: "i-lucide-list-ordered", "aria-label": "Nummereret liste" },
        { kind: "blockquote", icon: "i-lucide-text-quote", "aria-label": "Citat" },
        { slot: "image" }
    ],
    [
        { kind: "undo", icon: "i-lucide-undo", "aria-label": "Fortryd" },
        { kind: "redo", icon: "i-lucide-redo", "aria-label": "Gentag" },
        { kind: "clearFormatting", icon: "i-lucide-remove-formatting", "aria-label": "Fjern formatering" }
    ]
];

function isAllowedHref(href: string): boolean {
    return /^(https?:\/\/|mailto:|tel:|\/)/i.test(href);
}

function openLink(editor: Editor) {
    const { from, to } = editor.state.selection;
    linkRange.value = { from, to };
    linkHref.value = editor.getAttributes("link").href ?? "";
    linkError.value = "";
}

function applyLink(editor: Editor) {
    const href = linkHref.value.trim();
    if (!href) {
        removeLink(editor);
        return;
    }
    if (!isAllowedHref(href)) {
        linkError.value = "Brug en adresse, der starter med https://, mailto:, tel: eller /.";
        return;
    }

    const chain = editor.chain().focus().setTextSelection(linkRange.value);
    if (linkRange.value.from === linkRange.value.to && !editor.isActive("link")) {
        chain.insertContent({ type: "text", text: href, marks: [{ type: "link", attrs: { href } }] }).run();
    } else {
        chain.extendMarkRange("link").setLink({ href }).run();
    }
    linkOpen.value = false;
}

function removeLink(editor: Editor) {
    editor.chain().focus().setTextSelection(linkRange.value).extendMarkRange("link").unsetLink().run();
    linkOpen.value = false;
}

async function onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = "";
    if (!file) return;

    uploading.value = true;
    try {
        const stored = await service.uploadImage(file);
        const ready = await fileService.waitUntilReady(stored.publicId);
        const editor = editorRef.value?.editor;
        editor?.chain().focus().setTextSelection(editor.state.selection.to).setImage({ src: service.publicImageUrl(stored.publicId), alt: "" }).run();
        if (!ready) notify.error("Billedet bliver stadig behandlet og vises, når det er klar.");
    } catch (e) {
        notify.error(getErrorMessage(e, "Billedet kunne ikke uploades."));
    } finally {
        uploading.value = false;
    }
}
</script>
