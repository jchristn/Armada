from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelScorecardMetric")

_WIRE_NAMES = camel_names(
    "Key",
    "Description",
    "Available",
    "UnavailableReason",
    "Count",
    "Of",
    "Rate",
    "Lower",
    "Upper",
    "Total",
    "Value",
    "Unit",
)


@_attrs_define
class ModelScorecardMetric:
    """
    Attributes:
        key (str):
        description (str):
        available (bool):
        unavailable_reason (None | str | Unset):
        count (int | None | Unset):
        of (int | None | Unset):
        rate (float | None | Unset):
        lower (float | None | Unset):
        upper (float | None | Unset):
        total (int | None | Unset):
        value (float | None | Unset):
        unit (None | str | Unset):
    """

    key: str
    description: str
    available: bool
    unavailable_reason: None | str | Unset = UNSET
    count: int | None | Unset = UNSET
    of: int | None | Unset = UNSET
    rate: float | None | Unset = UNSET
    lower: float | None | Unset = UNSET
    upper: float | None | Unset = UNSET
    total: int | None | Unset = UNSET
    value: float | None | Unset = UNSET
    unit: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        description = self.description

        available = self.available

        unavailable_reason: None | str | Unset
        if isinstance(self.unavailable_reason, Unset):
            unavailable_reason = UNSET
        else:
            unavailable_reason = self.unavailable_reason

        count: int | None | Unset
        if isinstance(self.count, Unset):
            count = UNSET
        else:
            count = self.count

        of: int | None | Unset
        if isinstance(self.of, Unset):
            of = UNSET
        else:
            of = self.of

        rate: float | None | Unset
        if isinstance(self.rate, Unset):
            rate = UNSET
        else:
            rate = self.rate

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

        total: int | None | Unset
        if isinstance(self.total, Unset):
            total = UNSET
        else:
            total = self.total

        value: float | None | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        unit: None | str | Unset
        if isinstance(self.unit, Unset):
            unit = UNSET
        else:
            unit = self.unit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Description": description,
                "Available": available,
            }
        )
        if unavailable_reason is not UNSET:
            field_dict["UnavailableReason"] = unavailable_reason
        if count is not UNSET:
            field_dict["Count"] = count
        if of is not UNSET:
            field_dict["Of"] = of
        if rate is not UNSET:
            field_dict["Rate"] = rate
        if lower is not UNSET:
            field_dict["Lower"] = lower
        if upper is not UNSET:
            field_dict["Upper"] = upper
        if total is not UNSET:
            field_dict["Total"] = total
        if value is not UNSET:
            field_dict["Value"] = value
        if unit is not UNSET:
            field_dict["Unit"] = unit

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        description = d.pop("Description")

        available = d.pop("Available")

        def _parse_unavailable_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unavailable_reason = _parse_unavailable_reason(d.pop("UnavailableReason", UNSET))

        def _parse_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        count = _parse_count(d.pop("Count", UNSET))

        def _parse_of(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        of = _parse_of(d.pop("Of", UNSET))

        def _parse_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        rate = _parse_rate(d.pop("Rate", UNSET))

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

        def _parse_total(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        total = _parse_total(d.pop("Total", UNSET))

        def _parse_value(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_unit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unit = _parse_unit(d.pop("Unit", UNSET))

        model_scorecard_metric = cls(
            key=key,
            description=description,
            available=available,
            unavailable_reason=unavailable_reason,
            count=count,
            of=of,
            rate=rate,
            lower=lower,
            upper=upper,
            total=total,
            value=value,
            unit=unit,
        )

        model_scorecard_metric.additional_properties = d
        return model_scorecard_metric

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
