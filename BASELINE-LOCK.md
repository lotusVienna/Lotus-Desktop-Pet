# Baseline and product identity lock

- Product identity: **Lotus Desktop Pet**.
- Repository slug: **lotus-desktop-pet**.
- Historical source baseline: **v0.2.2**, archived in `history/`.
- Do not roll back to v0.1.4.
- Current technical starting point: uploaded modular rebuild `v0.4.0-alpha.2`, renamed and adapted for the generic product identity.
- Yunara is the first replaceable character pack, not the application identity.
- Future characters must not require changes to the WPF shell or animation runtime.
- VPet Core migration is discontinued and is not a dependency.
- The application remains offline unless the user explicitly invokes the update check.
