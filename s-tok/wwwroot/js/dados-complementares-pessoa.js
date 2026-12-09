document.addEventListener("show.bs.modal", (event) => {
    const modal = event.target;
    if (!modal.matches("#modalDocumento, #modalContato, #modalEndereco")) return;

    const trigger = event.relatedTarget;
    const content = modal.querySelector(".modal-content");
    const fields = content.querySelectorAll("input[name], select[name], textarea[name]");

    fields.forEach((field) => {
        if (field.name === "PessoaId") return;
        if (field.type === "checkbox") {
            field.checked = false;
        } else if (field.name === "Id") {
            field.value = "0";
        } else {
            field.value = "";
        }
    });

    if (trigger?.hasAttribute("data-modal-editar")) {
        const mapping = {
            Id: "id",
            Tipo: "tipo",
            Numero: "numero",
            Valor: "valor",
            Observacao: "observacao",
            Logradouro: "logradouro",
            Numero: "numero",
            Complemento: "complemento",
            Bairro: "bairro",
            Cidade: "cidade",
            Uf: "uf",
            Cep: "cep",
            Principal: "principal"
        };

        fields.forEach((field) => {
            const dataName = mapping[field.name];
            if (!dataName || !trigger.hasAttribute(`data-${dataName}`)) return;

            const value = trigger.getAttribute(`data-${dataName}`);
            if (field.type === "checkbox") {
                field.checked = value === "true";
            } else {
                field.value = value ?? "";
            }
        });
    }

    const errorBox = content.querySelector("[data-modal-erro]");
    if (errorBox) {
        errorBox.classList.add("d-none");
        errorBox.textContent = "";
    }
});

document.addEventListener("click", async (event) => {
    const button = event.target.closest("[data-modal-salvar]");
    if (!button) return;

    const content = button.closest(".modal-content");
    const modal = button.closest(".modal");
    const errorBox = content.querySelector("[data-modal-erro]");
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    errorBox.classList.add("d-none");
    errorBox.textContent = "";

    const data = new FormData();
    content.querySelectorAll("input[name], select[name], textarea[name]")
        .forEach((field) => {
            if (field.type === "checkbox") {
                data.append(field.name, field.checked ? "true" : "false");
            } else {
                data.append(field.name, field.value);
            }
        });

    if (token) data.append("__RequestVerificationToken", token);

    button.disabled = true;
    const originalText = button.textContent;
    button.textContent = "Salvando...";

    try {
        const response = await fetch(content.dataset.modalEndpoint, {
            method: "POST",
            body: data,
            headers: token ? { "RequestVerificationToken": token } : {}
        });

        const result = await response.json();

        if (!response.ok || !result.sucesso) {
            const messages = result.erros || [result.mensagem || "Não foi possível salvar os dados."];
            errorBox.textContent = messages.join(" ");
            errorBox.classList.remove("d-none");
            return;
        }

        bootstrap.Modal.getOrCreateInstance(modal).hide();
        window.location.reload();
    } catch (error) {
        console.error("Erro ao salvar dados complementares:", error);
        errorBox.textContent = "Falha de comunicação. Verifique sua conexão e tente novamente.";
        errorBox.classList.remove("d-none");
    } finally {
        button.disabled = false;
        button.textContent = originalText;
    }
});
