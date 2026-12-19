from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.insight_dimension_enum import InsightDimensionEnum
from ..models.insight_kind_enum import InsightKindEnum
from ..models.insight_unit_enum import InsightUnitEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="InsightDefinition")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Text",
    "Kind",
    "Unit",
    "SmallestDenominator",
    "CountedFrom",
    "Filters",
    "Numerator",
    "Denominator",
    "HigherIsBetter",
)


@_attrs_define
class InsightDefinition:
    """
    Attributes:
        id (str):
        name (str):
        text (str):
        kind (InsightKindEnum):
        unit (InsightUnitEnum):
        smallest_denominator (int):
        counted_from (str):
        filters (list[InsightDimensionEnum]):
        numerator (None | str | Unset):
        denominator (None | str | Unset):
        higher_is_better (bool | None | Unset):
    """

    id: str
    name: str
    text: str
    kind: InsightKindEnum
    unit: InsightUnitEnum
    smallest_denominator: int
    counted_from: str
    filters: list[InsightDimensionEnum]
    numerator: None | str | Unset = UNSET
    denominator: None | str | Unset = UNSET
    higher_is_better: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        text = self.text

        kind = self.kind.value

        unit = self.unit.value

        smallest_denominator = self.smallest_denominator

        counted_from = self.counted_from

        filters = []
        for filters_item_data in self.filters:
            filters_item = filters_item_data.value
            filters.append(filters_item)

        numerator: None | str | Unset
        if isinstance(self.numerator, Unset):
            numerator = UNSET
        else:
            numerator = self.numerator

        denominator: None | str | Unset
        if isinstance(self.denominator, Unset):
            denominator = UNSET
        else:
            denominator = self.denominator

        higher_is_better: bool | None | Unset
        if isinstance(self.higher_is_better, Unset):
            higher_is_better = UNSET
        else:
            higher_is_better = self.higher_is_better

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Text": text,
                "Kind": kind,
                "Unit": unit,
                "SmallestDenominator": smallest_denominator,
                "CountedFrom": counted_from,
                "Filters": filters,
            }
        )
        if numerator is not UNSET:
            field_dict["Numerator"] = numerator
        if denominator is not UNSET:
            field_dict["Denominator"] = denominator
        if higher_is_better is not UNSET:
            field_dict["HigherIsBetter"] = higher_is_better

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        text = d.pop("Text")

        kind = InsightKindEnum(d.pop("Kind"))

        unit = InsightUnitEnum(d.pop("Unit"))

        smallest_denominator = d.pop("SmallestDenominator")

        counted_from = d.pop("CountedFrom")

        filters = []
        _filters = d.pop("Filters")
        for filters_item_data in _filters:
            filters_item = InsightDimensionEnum(filters_item_data)

            filters.append(filters_item)

        def _parse_numerator(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        numerator = _parse_numerator(d.pop("Numerator", UNSET))

        def _parse_denominator(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        denominator = _parse_denominator(d.pop("Denominator", UNSET))

        def _parse_higher_is_better(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        higher_is_better = _parse_higher_is_better(d.pop("HigherIsBetter", UNSET))

        insight_definition = cls(
            id=id,
            name=name,
            text=text,
            kind=kind,
            unit=unit,
            smallest_denominator=smallest_denominator,
            counted_from=counted_from,
            filters=filters,
            numerator=numerator,
            denominator=denominator,
            higher_is_better=higher_is_better,
        )

        insight_definition.additional_properties = d
        return insight_definition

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
