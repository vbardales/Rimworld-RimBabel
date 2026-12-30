# The translation window: what the player sees while a translation runs and when it ends, in a real game, with no real service
# (the fake server of TranslationSteps.cs answers on the loopback address). The scenarios with a capture are @review: the captures show
# the window a person has to read, especially the stop cause, which sits at the end of the text.
#
# What it proves that the offline tests cannot: the developer-menu entry opens the window on the main thread and the worker
# thread only leaves a status for it; a second launch while one runs is refused and opens no second window; closing the window
# early changes nothing (the result is still logged); an address that answers nothing, or answers slower than the request
# timeout, ends in a stop whose cause is shown, never in a success.
#
# The mod translated is this suite's own companion, "RimBabel - Pickle tests": five known texts (see 01-package.feature).
@timeout:180
Feature: the translation window shows the run and its result

  Background:
    Given RimBabel: a fake translation server is listening
    And RimBabel: the engine is the fake server
    And RimBabel: no package exists yet for the mod "RimBabel - Pickle tests" in "French" on this run
    And RimBabel: the shared dictionary file of "French" does not exist

  @review
  Scenario: a translation started from the developer menu opens the window, then shows the success with 5 texts
    When RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    Then RimBabel: the translation window is open
    And RimBabel: the translation window shows a success with 5 texts
    And I take a screenshot "RimBabel window, success"
    And no errors were logged

  @review
  Scenario: an address where nothing answers shows a stop with its cause, never a success
    Given RimBabel: the engine address is one that nothing listens on
    When RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    Then RimBabel: the translation window is open
    And RimBabel: the translation window shows a stop with its cause
    And I take a screenshot "RimBabel window, stopped by a dead address"
    And no errors were logged

  Scenario: a second launch while the first runs is refused and opens no second window
    Given RimBabel: the fake server answers after 20 seconds
    When RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    And RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    Then RimBabel: the first translation is still running
    And RimBabel: only one translation window is open
    And RimBabel: the translation window shows a success with 5 texts
    And no errors were logged

  Scenario: a window closed during the translation changes nothing, the result is still logged
    Given RimBabel: the fake server answers after 3 seconds
    When RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    Then RimBabel: the translation window is open
    When RimBabel: I close the translation window
    Then RimBabel: the translation finished and its result was logged
    And no errors were logged

  @review
  Scenario: a server slower than the request timeout ends in a stop that names the timeout
    Given RimBabel: the request timeout is 30 seconds
    And RimBabel: the fake server answers after 45 seconds
    When RimBabel: I start the translation of the mod "RimBabel - Pickle tests" into "French" from the developer menu
    Then RimBabel: the translation window is open
    When RimBabel: the translation window draws for 5 frames
    And I take a screenshot "RimBabel window, running"
    Then RimBabel: the stop cause names the timeout of 30 seconds
    And I take a screenshot "RimBabel window, stopped by the timeout"
    And no errors were logged
