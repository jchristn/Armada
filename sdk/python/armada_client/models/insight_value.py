from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.insight_unit_enum import InsightUnitEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="InsightValue")

_WIRE_NAMES = camel_names(
    "DefinitionId",
    "Unit",
    "Withheld",
    "Estimated",
    "Unavailable",
    "Text",
    "Value",
    "Numerator",
    "Denominator",
    "Lower",
    "Upper",
    "P90",
    "UnavailableReason",
)


@_attrs_define
class InsightValue:
    """
    Attributes:
        definition_id (str):
        unit (InsightUnitEnum):
        withheld (bool):
        estimated (bool):
        unavailable (bool):
        text (str):
        value (float | None | Unset):
        numerator (int | None | Unset):
        denominator (int | None | Unset):
        lower (float | None | Unset):
        upper (float | None | Unset):
        p90 (float | None | Unset):
        unavailable_reason (None | str | Unset):
    """

    definition_id: str
    unit: InsightUnitEnum
    withheld: bool
    estimated: bool
    unavailable: bool
    text: str
    value: float | None | Unset = UNSET
    numerator: int | None | Unset = UNSET
    denominator: int | None | Unset = UNSET
    lower: float | None | Unset = UNSET
    upper: float | None | Unset = UNSET
    p90: float | None | Unset = UNSET
    unavailable_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        definition_id = self.definition_id

        unit = self.unit.value

        withheld = self.withheld

        estimated = self.estimated

        unavailable = self.unavailable

        text = self.text

        value: float | None | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        numerator: int | None | Unset
        if isinstance(self.numerator, Unset):
            numerator = UNSET
        else:
            numerator = self.numerator

        denominator: int | None | Unset
        if isinstance(self.denominator, Unset):
            denominator = UNSET
        else:
            denominator = self.denominator

        lower: float | None | Unset
        if isinstance(self.lower, Unset):
            lower = UNSET
        else:
            lower = self.lower

        upper: float | None | Unset
        if isinstance(self.upper, Unset):
            upper = UNSET
        else:
            upper = self.upper

        p90: float | None | Unset
        if isinstance(self.p90, Unset):
            p90 = UNSET
        else:
            p90 = self.p90

        unavailable_reason: None | str | Unset
        if isinstance(self.unavailable_reason, Unset):
            unavailable_reason = UNSET
        else:
            unavailable_reason = self.unavailable_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DefinitionId": definition_id,
                "Unit": unit,
                "Withheld": withheld,
                "Estimated": estimated,
                "Unavailable": unavailable,
                "Text": text,
            }
        )
        if value is not UNSET:
            field_dict["Value"] = value
        if numerator is not UNSET:
            field_dict["Numerator"] = numerator
        if denominator is not UNSET:
            field_dict["Denominator"] = denominator
        if lower is not UNSET:
            field_dict["Lower"] = lower
        if upper is not UNSET:
            field_dict["Upper"] = upper
        if p90 is not UNSET:
            field_dict["P90"] = p90
        if unavailable_reason is not UNSET:
            field_dict["UnavailableReason"] = unavailable_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        definition_id = d.pop("DefinitionId")

        unit = InsightUnitEnum(d.pop("Unit"))

        withheld = d.pop("Withheld")

        estimated = d.pop("Estimated")

        unavailable = d.pop("Unavailable")

        text = d.pop("Text")

        def _parse_value(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_numerator(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        numerator = _parse_numerator(d.pop("Numerator", UNSET))

        def _parse_denominator(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        denominator = _parse_denominator(d.pop("Denominator", UNSET))

        def _parse_lower(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        lower = _parse_lower(d.pop("Lower", UNSET))

        def _parse_upper(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        upper = _parse_upper(d.pop("Upper", UNSET))

        def _parse_p90(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        p90 = _parse_p90(d.pop("P90", UNSET))

        def _parse_unavailable_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unavailable_reason = _parse_unavailable_reason(d.pop("UnavailableReason", UNSET))

        insight_value = cls(
            definition_id=definition_id,
            unit=unit,
            withheld=withheld,
            estimated=estimated,
            unavailable=unavailable,
            text=text,
            value=value,
            numerator=numerator,
            denominator=denominator,
            lower=lower,
            upper=upper,
            p90=p90,
            unavailable_reason=unavailable_reason,
        )

        insight_value.additional_properties = d
        return insight_value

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
