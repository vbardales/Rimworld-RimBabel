# A large real mod, translated end to end with the fake server of TranslationSteps.cs: nothing leaves the computer.
# What it proves that the suite's own five texts cannot: the scan of many defs and patches, the batches of a long run, a
# package of that size written and read again, and the game that stays free of errors meanwhile.
# What it does not prove: the quality of a real engine, nor the time a real one takes.
# Pass: wsl-deps.gros-mod.map (Dubs Bad Hygiene). Polish, the language of the report behind this version.
@timeout:300 @requires:dubwise.dubsbadhygiene
Feature: a large real mod is translated

  Background:
    Given RimBabel: a fake translation server is listening
    And RimBabel: the engine is the fake server
    And RimBabel: installed translations are not reused
    And RimBabel: no package exists yet for the mod "Dubs Bad Hygiene" in "Polish" on this run
    And RimBabel: the shared dictionary file of "Polish" does not exist

  @review
  Scenario: a large mod started from the developer menu ends in a success window
    When RimBabel: I start the translation of the mod "Dubs Bad Hygiene" into "Polish" from the developer menu
    Then RimBabel: the translation window is open
    And RimBabel: the translation window shows a success with at least 500 texts
    And I take a screenshot "RimBabel window, large mod"
    And no errors were logged

  Scenario: a second run on the large mod sends nothing again
    When RimBabel: I translate the mod "Dubs Bad Hygiene" into "Polish" with the chosen engine
    And RimBabel: I translate the mod "Dubs Bad Hygiene" into "Polish" with the chosen engine
    Then RimBabel: the engine translated 0 texts and refused none
    And no errors were logged
