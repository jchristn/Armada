from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_detection_gap_enum import BlackBoxDetectionGapEnum
from ..models.black_box_self_healable_enum import BlackBoxSelfHealableEnum
from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_proposed_change import BlackBoxProposedChange
    from ..models.black_box_regression_test import BlackBoxRegressionTest


T = TypeVar("T", bound="BlackBoxResilience")

_WIRE_NAMES = camel_names(
    "InScope",
    "SelfHealable",
    "DetectionGapKind",
    "CodePointers",
    "ProposedChanges",
    "Severity",
    "Occurrences30Days",
    "ArmadaVersionCount",
    "AttemptedRecoveries",
    "RuleIds",
    "ScopeReason",
    "SelfHealingProposal",
    "DetectionGap",
    "Invariant",
    "ArmadaVersion",
    "ArmadaCommit",
    "RegressionTest",
    "NoChangeReason",
)


@_attrs_define
class BlackBoxResilience:
    """
    Attributes:
        in_scope (bool):
        self_healable (BlackBoxSelfHealableEnum):
        detection_gap_kind (BlackBoxDetectionGapEnum):
        code_pointers (list[str]):
        proposed_changes (list[BlackBoxProposedChange]):
        severity (BlackBoxSeverityEnum):
        occurrences_30_days (int):
        armada_version_count (int):
        attempted_recoveries (list[str]):
        rule_ids (list[str]):
        scope_reason (None | str | Unset):
        self_healing_proposal (None | str | Unset):
        detection_gap (None | str | Unset):
        invariant (None | str | Unset):
        armada_version (None | str | Unset):
        armada_commit (None | str | Unset):
        regression_test (BlackBoxRegressionTest | None | Unset):
        no_change_reason (None | str | Unset):
    """

    in_scope: bool
    self_healable: BlackBoxSelfHealableEnum
    detection_gap_kind: BlackBoxDetectionGapEnum
    code_pointers: list[str]
    proposed_changes: list[BlackBoxProposedChange]
    severity: BlackBoxSeverityEnum
    occurrences_30_days: int
    armada_version_count: int
    attempted_recoveries: list[str]
    rule_ids: list[str]
    scope_reason: None | str | Unset = UNSET
    self_healing_proposal: None | str | Unset = UNSET
    detection_gap: None | str | Unset = UNSET
    invariant: None | str | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    armada_commit: None | str | Unset = UNSET
    regression_test: BlackBoxRegressionTest | None | Unset = UNSET
    no_change_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_regression_test import BlackBoxRegressionTest  # noqa: PLC0415

        in_scope = self.in_scope

        self_healable = self.self_healable.value

        detection_gap_kind = self.detection_gap_kind.value

        code_pointers = self.code_pointers

        proposed_changes = []
        for proposed_changes_item_data in self.proposed_changes:
            proposed_changes_item = proposed_changes_item_data.to_dict()
            proposed_changes.append(proposed_changes_item)

        severity = self.severity.value

        occurrences_30_days = self.occurrences_30_days

        armada_version_count = self.armada_version_count

        attempted_recoveries = self.attempted_recoveries

        rule_ids = self.rule_ids

        scope_reason: None | str | Unset
        if isinstance(self.scope_reason, Unset):
            scope_reason = UNSET
        else:
            scope_reason = self.scope_reason

        self_healing_proposal: None | str | Unset
        if isinstance(self.self_healing_proposal, Unset):
            self_healing_proposal = UNSET
        else:
            self_healing_proposal = self.self_healing_proposal

        detection_gap: None | str | Unset
        if isinstance(self.detection_gap, Unset):
            detection_gap = UNSET
        else:
            detection_gap = self.detection_gap

        invariant: None | str | Unset
        if isinstance(self.invariant, Unset):
            invariant = UNSET
        else:
            invariant = self.invariant

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        armada_commit: None | str | Unset
        if isinstance(self.armada_commit, Unset):
            armada_commit = UNSET
        else:
            armada_commit = self.armada_commit

        regression_test: dict[str, Any] | None | Unset
        if isinstance(self.regression_test, Unset):
            regression_test = UNSET
        elif isinstance(self.regression_test, BlackBoxRegressionTest):
            regression_test = self.regression_test.to_dict()
        else:
            regression_test = self.regression_test

        no_change_reason: None | str | Unset
        if isinstance(self.no_change_reason, Unset):
            no_change_reason = UNSET
        else:
            no_change_reason = self.no_change_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "InScope": in_scope,
                "SelfHealable": self_healable,
                "DetectionGapKind": detection_gap_kind,
                "CodePointers": code_pointers,
                "ProposedChanges": proposed_changes,
                "Severity": severity,
                "Occurrences30Days": occurrences_30_days,
                "ArmadaVersionCount": armada_version_count,
                "AttemptedRecoveries": attempted_recoveries,
                "RuleIds": rule_ids,
            }
        )
        if scope_reason is not UNSET:
            field_dict["ScopeReason"] = scope_reason
        if self_healing_proposal is not UNSET:
            field_dict["SelfHealingProposal"] = self_healing_proposal
        if detection_gap is not UNSET:
            field_dict["DetectionGap"] = detection_gap
        if invariant is not UNSET:
            field_dict["Invariant"] = invariant
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version
        if armada_commit is not UNSET:
            field_dict["ArmadaCommit"] = armada_commit
        if regression_test is not UNSET:
            field_dict["RegressionTest"] = regression_test
        if no_change_reason is not UNSET:
            field_dict["NoChangeReason"] = no_change_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_proposed_change import BlackBoxProposedChange  # noqa: PLC0415
        from ..models.black_box_regression_test import BlackBoxRegressionTest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        in_scope = d.pop("InScope")

        self_healable = BlackBoxSelfHealableEnum(d.pop("SelfHealable"))

        detection_gap_kind = BlackBoxDetectionGapEnum(d.pop("DetectionGapKind"))

        code_pointers = cast(list[str], d.pop("CodePointers"))

        proposed_changes = []
        _proposed_changes = d.pop("ProposedChanges")
        for proposed_changes_item_data in _proposed_changes:
            proposed_changes_item = BlackBoxProposedChange.from_dict(proposed_changes_item_data)

            proposed_changes.append(proposed_changes_item)

        severity = BlackBoxSeverityEnum(d.pop("Severity"))

        occurrences_30_days = d.pop("Occurrences30Days")

        armada_version_count = d.pop("ArmadaVersionCount")

        attempted_recoveries = cast(list[str], d.pop("AttemptedRecoveries"))

        rule_ids = cast(list[str], d.pop("RuleIds"))

        def _parse_scope_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope_reason = _parse_scope_reason(d.pop("ScopeReason", UNSET))

        def _parse_self_healing_proposal(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        self_healing_proposal = _parse_self_healing_proposal(d.pop("SelfHealingProposal", UNSET))

        def _parse_detection_gap(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detection_gap = _parse_detection_gap(d.pop("DetectionGap", UNSET))

        def _parse_invariant(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        invariant = _parse_invariant(d.pop("Invariant", UNSET))

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        def _parse_armada_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_commit = _parse_armada_commit(d.pop("ArmadaCommit", UNSET))

        def _parse_regression_test(data: object) -> BlackBoxRegressionTest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                regression_test_type_0 = BlackBoxRegressionTest.from_dict(data)

                return regression_test_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxRegressionTest | None | Unset, data)

        regression_test = _parse_regression_test(d.pop("RegressionTest", UNSET))

        def _parse_no_change_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        no_change_reason = _parse_no_change_reason(d.pop("NoChangeReason", UNSET))

        black_box_resilience = cls(
            in_scope=in_scope,
            self_healable=self_healable,
            detection_gap_kind=detection_gap_kind,
            code_pointers=code_pointers,
            proposed_changes=proposed_changes,
            severity=severity,
            occurrences_30_days=occurrences_30_days,
            armada_version_count=armada_version_count,
            attempted_recoveries=attempted_recoveries,
            rule_ids=rule_ids,
            scope_reason=scope_reason,
            self_healing_proposal=self_healing_proposal,
            detection_gap=detection_gap,
            invariant=invariant,
            armada_version=armada_version,
            armada_commit=armada_commit,
            regression_test=regression_test,
            no_change_reason=no_change_reason,
        )

        black_box_resilience.additional_properties = d
        return black_box_resilience

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
