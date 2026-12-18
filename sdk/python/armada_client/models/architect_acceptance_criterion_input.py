from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ArchitectAcceptanceCriterionInput")

_WIRE_NAMES = camel_names(
    "id",
    "requirementIds",
    "decisionIndexes",
    "scenario",
    "expected",
    "verification",
    "negativeCases",
    "negativeCasesNotApplicableReason",
)


@_attrs_define
class ArchitectAcceptanceCriterionInput:
    """
    Attributes:
        id (None | str | Unset):
        requirement_ids (list[str] | Unset):
        decision_indexes (list[int] | None | Unset):
        scenario (None | str | Unset):
        expected (None | str | Unset):
        verification (None | str | Unset):
        negative_cases (list[str] | Unset):
        negative_cases_not_applicable_reason (None | str | Unset):
    """

    id: None | str | Unset = UNSET
    requirement_ids: list[str] | Unset = UNSET
    decision_indexes: list[int] | None | Unset = UNSET
    scenario: None | str | Unset = UNSET
    expected: None | str | Unset = UNSET
    verification: None | str | Unset = UNSET
    negative_cases: list[str] | Unset = UNSET
    negative_cases_not_applicable_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id: None | str | Unset
        if isinstance(self.id, Unset):
            id = UNSET
        else:
            id = self.id

        requirement_ids: list[str] | Unset = UNSET
        if not isinstance(self.requirement_ids, Unset):
            requirement_ids = self.requirement_ids

        decision_indexes: list[int] | None | Unset
        if isinstance(self.decision_indexes, Unset):
            decision_indexes = UNSET
        elif isinstance(self.decision_indexes, list):
            decision_indexes = self.decision_indexes

        else:
            decision_indexes = self.decision_indexes

        scenario: None | str | Unset
        if isinstance(self.scenario, Unset):
            scenario = UNSET
        else:
            scenario = self.scenario

        expected: None | str | Unset
        if isinstance(self.expected, Unset):
            expected = UNSET
        else:
            expected = self.expected

        verification: None | str | Unset
        if isinstance(self.verification, Unset):
            verification = UNSET
        else:
            verification = self.verification

        negative_cases: list[str] | Unset = UNSET
        if not isinstance(self.negative_cases, Unset):
            negative_cases = self.negative_cases

        negative_cases_not_applicable_reason: None | str | Unset
        if isinstance(self.negative_cases_not_applicable_reason, Unset):
            negative_cases_not_applicable_reason = UNSET
        else:
            negative_cases_not_applicable_reason = self.negative_cases_not_applicable_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["id"] = id
        if requirement_ids is not UNSET:
            field_dict["requirementIds"] = requirement_ids
        if decision_indexes is not UNSET:
            field_dict["decisionIndexes"] = decision_indexes
        if scenario is not UNSET:
            field_dict["scenario"] = scenario
        if expected is not UNSET:
            field_dict["expected"] = expected
        if verification is not UNSET:
            field_dict["verification"] = verification
        if negative_cases is not UNSET:
            field_dict["negativeCases"] = negative_cases
        if negative_cases_not_applicable_reason is not UNSET:
            field_dict["negativeCasesNotApplicableReason"] = negative_cases_not_applicable_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        id = _parse_id(d.pop("id", UNSET))

        requirement_ids = cast(list[str], d.pop("requirementIds", UNSET))

        def _parse_decision_indexes(data: object) -> list[int] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                decision_indexes_type_0 = cast(list[int], data)

                return decision_indexes_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[int] | None | Unset, data)

        decision_indexes = _parse_decision_indexes(d.pop("decisionIndexes", UNSET))

        def _parse_scenario(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scenario = _parse_scenario(d.pop("scenario", UNSET))

        def _parse_expected(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        expected = _parse_expected(d.pop("expected", UNSET))

        def _parse_verification(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verification = _parse_verification(d.pop("verification", UNSET))

        negative_cases = cast(list[str], d.pop("negativeCases", UNSET))

        def _parse_negative_cases_not_applicable_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        negative_cases_not_applicable_reason = _parse_negative_cases_not_applicable_reason(
            d.pop("negativeCasesNotApplicableReason", UNSET)
        )

        architect_acceptance_criterion_input = cls(
            id=id,
            requirement_ids=requirement_ids,
            decision_indexes=decision_indexes,
            scenario=scenario,
            expected=expected,
            verification=verification,
            negative_cases=negative_cases,
            negative_cases_not_applicable_reason=negative_cases_not_applicable_reason,
        )

        architect_acceptance_criterion_input.additional_properties = d
        return architect_acceptance_criterion_input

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
