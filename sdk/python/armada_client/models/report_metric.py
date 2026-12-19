from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReportMetric")

_WIRE_NAMES = camel_names(
    "Name",
    "Label",
    "Value",
    "Counted",
    "Unit",
    "Source",
)


@_attrs_define
class ReportMetric:
    """
    Attributes:
        name (str):
        label (str):
        value (float):
        counted (bool):
        unit (None | str | Unset):
        source (None | str | Unset):
    """

    name: str
    label: str
    value: float
    counted: bool
    unit: None | str | Unset = UNSET
    source: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        label = self.label

        value = self.value

        counted = self.counted

        unit: None | str | Unset
        if isinstance(self.unit, Unset):
            unit = UNSET
        else:
            unit = self.unit

        source: None | str | Unset
        if isinstance(self.source, Unset):
            source = UNSET
        else:
            source = self.source

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Label": label,
                "Value": value,
                "Counted": counted,
            }
        )
        if unit is not UNSET:
            field_dict["Unit"] = unit
        if source is not UNSET:
            field_dict["Source"] = source

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        label = d.pop("Label")

        value = d.pop("Value")

        counted = d.pop("Counted")

        def _parse_unit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        unit = _parse_unit(d.pop("Unit", UNSET))

        def _parse_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source = _parse_source(d.pop("Source", UNSET))

        report_metric = cls(
            name=name,
            label=label,
            value=value,
            counted=counted,
            unit=unit,
            source=source,
        )

        report_metric.additional_properties = d
        return report_metric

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
