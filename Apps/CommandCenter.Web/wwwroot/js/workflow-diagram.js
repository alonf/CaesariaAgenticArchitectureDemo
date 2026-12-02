// Renders the remediation workflow's Mermaid diagram (generated server-side from the code-built
// graph, or derived from the declarative YAML) into the Command Center panel. Mermaid is vendored
// locally; nothing loads from a CDN.
window.caesareaWorkflow = {
    render: async function (elementId, definition) {
        const element = document.getElementById(elementId);
        if (!element || !window.mermaid || !definition) {
            return;
        }

        const theme = document.documentElement.getAttribute("data-theme") === "dark" ? "dark" : "neutral";
        window.mermaid.initialize({ startOnLoad: false, theme: theme, securityLevel: "strict" });

        try {
            const { svg } = await window.mermaid.render(elementId + "-svg", definition);
            element.innerHTML = svg;
        } catch (error) {
            element.textContent = "The workflow diagram could not be rendered: " + error;
        }
    },

    // Projects the live run onto the rendered diagram.
    //
    // Nodes: each step's node gets a wf-<status> class (running, waiting, completed, declined,
    // skipped, unresolved, failed). Nodes are matched by their label text - the step id, optionally
    // suffixed by Mermaid, e.g. "validate (Start)" - so the mapping survives generated element ids.
    //
    // Edges: the path the run took is colored by where each transition led - wfpath-ok into a node
    // that did its job, wfpath-bad into one that declined, failed or stayed unresolved, wfpath-skip
    // into one that deliberately changed nothing, wfpath-active into the step still running or
    // waiting - and while a run is on screen every edge it did not take is wfpath-dim. Mermaid
    // names an edge L_<from>_<to>_<n> (in its id or data-id), which is how a transition is found.
    highlight: function (elementId, states, traversed, hasRun) {
        const element = document.getElementById(elementId);
        if (!element) {
            return;
        }

        const stepStates = states || {};

        for (const node of element.querySelectorAll("g.node")) {
            // Sweep every state mark, whatever it was: a rerun must never inherit the previous
            // run's colors (a leftover wf-declined would out-rank a fresh wf-completed in CSS).
            node.classList.remove(...[...node.classList].filter(mark => mark.startsWith("wf-")));
            const label = (node.textContent || "").trim();
            const key = Object.keys(stepStates).find(id => label === id || label.startsWith(id + " "));

            if (key && stepStates[key]) {
                node.classList.add("wf-" + stepStates[key]);
            }
        }

        const taken = new Set((traversed || []).map(edge => edge.from + "->" + edge.to));
        const edgeKey = function (item) {
            for (const attribute of ["data-id", "id"]) {
                const match = /(?:^|[-_])L[-_]([A-Za-z0-9]+)[-_]([A-Za-z0-9]+)[-_]\d+$/.exec(item.getAttribute(attribute) || "");
                if (match) {
                    return { key: match[1] + "->" + match[2], to: match[2] };
                }
            }

            return null;
        };
        const pathClass = function (status) {
            switch (status) {
                case "completed":
                    return "wfpath-ok";
                case "declined":
                case "failed":
                case "unresolved":
                    return "wfpath-bad";
                case "skipped":
                    return "wfpath-skip";
                default:
                    return "wfpath-active";
            }
        };

        // Edge paths and their "conditional" labels carry the same edge name.
        for (const item of element.querySelectorAll("path, g.edgeLabel, g.label, foreignObject, span.edgeLabel")) {
            const edge = edgeKey(item);
            if (!edge) {
                continue;
            }

            item.classList.remove(...[...item.classList].filter(mark => mark.startsWith("wfpath-")));

            if (taken.has(edge.key)) {
                item.classList.add(pathClass(stepStates[edge.to]));
            } else if (hasRun) {
                item.classList.add("wfpath-dim");
            }
        }
    }
};
