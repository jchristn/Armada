from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_config_source_enum import BlackBoxConfigSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxDoctorFinding")

_WIRE_NAMES = camel_names(
    "Key",
    "Setting",
    "Scope",
    "Count",
    "FirstSeenUtc",
    "LastSeenUtc",
    "ExampleEntryId",
    "Applicable",
    "RuleId",
    "RecommendationId",
    "CurrentValue",
    "SuggestedValue",
    "Rationale",
    "ExampleMissionId",
)


@_attrs_define
class BlackBoxDoctorFinding:
    """
    Attributes:
        key (str):
        setting (str):
        scope (BlackBoxConfigSourceEnum):
        count (int):
        first_seen_utc (datetime.datetime):
        last_seen_utc (datetime.datetime):
        example_entry_id (str):
        applicable (bool):
        rule_id (None | str | Unset):
        recommendation_id (None | str | Unset):
        current_value (None | str | Unset):
        suggested_value (None | str | Unset):
        rationale (None | str | Unset):
        example_mission_id (None | str | Unset):
    """

    key: str
    setting: str
    scope: BlackBoxConfigSourceEnum
    count: int
    first_seen_utc: datetime.datetime
    last_seen_utc: datetime.datetime
    example_entry_id: str
    applicable: bool
    rule_id: None | str | Unset = UNSET
    recommendation_id: None | str | Unset = UNSET
    current_value: None | str | Unset = UNSET
    suggested_value: None | str | Unset = UNSET
    rationale: None | str | Unset = UNSET
    example_mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        setting = self.setting

        scope = self.scope.value

        count = self.count

        first_seen_utc = utc_text(self.first_seen_utc)

        last_seen_utc = utc_text(self.last_seen_utc)

        example_entry_id = self.example_entry_id

        applicable = self.applicable

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        recommendation_id: None | str | Unset
        if isinstance(self.recommendation_id, Unset):
            recommendation_id = UNSET
        else:
            recommendation_id = self.recommendation_id

        current_value: None | str | Unset
        if isinstance(self.current_value, Unset):
            current_value = UNSET
        else:
            current_value = self.current_value

        suggested_value: None | str | Unset
        if isinstance(self.suggested_value, Unset):
            suggested_value = UNSET
        else:
            suggested_value = self.suggested_value

        rationale: None | str | Unset
        if isinstance(self.rationale, Unset):
            rationale = UNSET
        else:
            rationale = self.rationale

        example_mission_id: None | str | Unset
        if isinstance(self.example_mission_id, Unset):
            example_mission_id = UNSET
        else:
            example_mission_id = self.example_mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Setting": setting,
                "Scope": scope,
                "Count": count,
                "FirstSeenUtc": first_seen_utc,
                "LastSeenUtc": last_seen_utc,
                "ExampleEntryId": example_entry_id,
                "Applicable": applicable,
            }
        )
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if recommendation_id is not UNSET:
            field_dict["RecommendationId"] = recommendation_id
        if current_value is not UNSET:
            field_dict["CurrentValue"] = current_value
        if suggested_value is not UNSET:
            field_dict["SuggestedValue"] = suggested_value
        if rationale is not UNSET:
            field_dict["Rationale"] = rationale
        if example_mission_id is not UNSET:
            field_dict["ExampleMissionId"] = example_mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        setting = d.pop("Setting")

        scope = BlackBoxConfigSourceEnum(d.pop("Scope"))

        count = d.pop("Count")

        first_seen_utc = datetime.datetime.fromisoformat(d.pop("FirstSeenUtc"))

        last_seen_utc = datetime.datetime.fromisoformat(d.pop("LastSeenUtc"))

        example_entry_id = d.pop("ExampleEntryId")

        applicable = d.pop("Applicable")

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_recommendation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recommendation_id = _parse_recommendation_id(d.pop("RecommendationId", UNSET))

        def _parse_current_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_value = _parse_current_value(d.pop("CurrentValue", UNSET))

        def _parse_suggested_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_value = _parse_suggested_value(d.pop("SuggestedValue", UNSET))

        def _parse_rationale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rationale = _parse_rationale(d.pop("Rationale", UNSET))

        def _parse_example_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        example_mission_id = _parse_example_mission_id(d.pop("ExampleMissionId", UNSET))

        black_box_doctor_finding = cls(
            key=key,
            setting=setting,
            scope=scope,
            count=count,
            first_seen_utc=first_seen_utc,
            last_seen_utc=last_seen_utc,
            example_entry_id=example_entry_id,
            applicable=applicable,
            rule_id=rule_id,
            recommendation_id=recommendation_id,
            current_value=current_value,
            suggested_value=suggested_value,
            rationale=rationale,
            example_mission_id=example_mission_id,
        )

        black_box_doctor_finding.additional_properties = d
        return black_box_doctor_finding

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
