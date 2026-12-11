# Wizard

The steps and model of the demonstration wizard opened from **Workspace > Wizard > Demo Wizard**.

`WinFormsDemoPlugin` builds the wizard with `WinFormsWizardBuilder<DemoWizardModel>` and `WithStepSizing(WizardStepSizing.EachStep)`, starting from a fresh `DemoWizardModel.Default` for each run. The steps run in the order **Name** (`EnterNameScreen`), **Age** (`EnterAgeScreen`), **No Going Back** (`CantGoBackScreen`) and **Review** (`ConfirmScreen`), and the finish handler shows the collected name and age. They have the step layout of the Framework [Log Output wizard](../../../src/Sphere10.Framework.Windows.Forms/Logging/README.md): each step is one group box docked to fill the step and captioned with what it asks, holding one table layout with labels above their controls and grey explanations beneath them, and no title or intro labels. Every step is designed 640 wide, so no explanation wraps at 100 %, and the review step lists the choices as `Name:` and `Age:` lines.

Every step derives from `DemoWizardScreenBase`, a non-generic `WinFormsWizardScreen<DemoWizardModel>` that the WinForms designer can open. The base sets `UpdateModelOnStateChanged` to `false`, so a step copies its input into the model only in `OnNext` after `Validate` succeeds, and restores it in `CopyModelToUI` when the step is shown again. The steps keep `WinFormsWizardScreen`'s default `MeasureHeight`, which `WizardStepLayout` computes as the group box's caption and borders plus its layout's preferred height at the wizard's width, so the dialog shows each step at the height its content needs. Screens registered in blocks are in [Screens](../Screens/README.md).

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`CantGoBackScreen`](CantGoBackScreen.cs) | class | **No Going Back** step that sets `HidePrevious` when presented, so the user cannot return to earlier steps. |
| [`ConfirmScreen`](ConfirmScreen.cs) | class | **Review** step that shows the collected name and age as `Label: Value` lines before Finish. |
| [`DemoWizardModel`](DemoWizardModel.cs) | class | Wizard session model with the trimmed name and nullable age, created unanswered by `Default`. |
| [`DemoWizardScreenBase`](DemoWizardScreenBase.cs) | class | Non-generic designer base for the demonstration steps that disables automatic model updates and measures each step from its group box. |
| [`EnterAgeScreen`](EnterAgeScreen.cs) | class | **Age** step that requires a non-negative whole-number age before advancing. |
| [`EnterNameScreen`](EnterNameScreen.cs) | class | **Name** step that requires a name and a checked confirmation box before advancing. |
