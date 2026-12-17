from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_fixture_resilience import BlackBoxFixtureResilience
    from ..models.black_box_record import BlackBoxRecord


T = TypeVar("T", bound="BlackBoxFixture")

_WIRE_NAMES = camel_names(
    "Name",
    "RulesVersion",
    "ExpectedRuleIds",
    "ExpectedTriage",
    "Record",
    "Description",
    "Source",
    "ExpectedResilience",
)


@_attrs_define
class BlackBoxFixture:
    """
    Attributes:
        name (str):
        rules_version (int):
        expected_rule_ids (list[str]):
        expected_triage (BlackBoxTriageEnum):
        record (BlackBoxRecord):
        description (None | str | Unset):
        source (None | str | Unset):
        expected_resilience (BlackBoxFixtureResilience | None | Unset):
    """

    name: str
    rules_version: int
    expected_rule_ids: list[str]
    expected_triage: BlackBoxTriageEnum
    record: BlackBoxRecord
    description: None | str | Unset = UNSET
    source: None | str | Unset = UNSET
    expected_resilience: BlackBoxFixtureResilience | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_fixture_resilience import BlackBoxFixtureResilience  # noqa: PLC0415

        name = self.name

        rules_version = self.rules_version

        expected_rule_ids = self.expected_rule_ids

        expected_triage = self.expected_triage.value

        record = self.record.to_dict()

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        source: None | str | Unset
        if isinstance(self.source, Unset):
            source = UNSET
        else:
            source = self.source

        expected_resilience: dict[str, Any] | None | Unset
        if isinstance(self.expected_resilience, Unset):
            expected_resilience = UNSET
        elif isinstance(self.expected_resilience, BlackBoxFixtureResilience):
            expected_resilience = self.expected_resilience.to_dict()
        else:
            expected_resilience = self.expected_resilience

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "RulesVersion": rules_version,
                "ExpectedRuleIds": expected_rule_ids,
                "ExpectedTriage": expected_triage,
                "Record": record,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if source is not UNSET:
            field_dict["Source"] = source
        if expected_resilience is not UNSET:
            field_dict["ExpectedResilience"] = expected_resilience

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_fixture_resilience import BlackBoxFixtureResilience  # noqa: PLC0415
        from ..models.black_box_record import BlackBoxRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        rules_version = d.pop("RulesVersion")

        expected_rule_ids = cast(list[str], d.pop("ExpectedRuleIds"))

        expected_triage = BlackBoxTriageEnum(d.pop("ExpectedTriage"))

        record = BlackBoxRecord.from_dict(d.pop("Record"))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source = _parse_source(d.pop("Source", UNSET))

        def _parse_expected_resilience(data: object) -> BlackBoxFixtureResilience | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                expected_resilience_type_0 = BlackBoxFixtureResilience.from_dict(data)

                return expected_resilience_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxFixtureResilience | None | Unset, data)

        expected_resilience = _parse_expected_resilience(d.pop("ExpectedResilience", UNSET))

        black_box_fixture = cls(
            name=name,
            rules_version=rules_version,
            expected_rule_ids=expected_rule_ids,
            expected_triage=expected_triage,
            record=record,
            description=description,
            source=source,
            expected_resilience=expected_resilience,
        )

        black_box_fixture.additional_properties = d
        return black_box_fixture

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
