from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StorageTable")

_WIRE_NAMES = camel_names(
    "Schema",
    "Name",
    "CountKind",
    "Rows",
    "DataBytes",
    "LogicalBytes",
    "IndexBytes",
    "Warning",
)


@_attrs_define
class StorageTable:
    """
    Attributes:
        schema (str):
        name (str):
        count_kind (str):
        rows (int | None | Unset):
        data_bytes (int | None | Unset):
        logical_bytes (int | None | Unset):
        index_bytes (int | None | Unset):
        warning (None | str | Unset):
    """

    schema: str
    name: str
    count_kind: str
    rows: int | None | Unset = UNSET
    data_bytes: int | None | Unset = UNSET
    logical_bytes: int | None | Unset = UNSET
    index_bytes: int | None | Unset = UNSET
    warning: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        schema = self.schema

        name = self.name

        count_kind = self.count_kind

        rows: int | None | Unset
        if isinstance(self.rows, Unset):
            rows = UNSET
        else:
            rows = self.rows

        data_bytes: int | None | Unset
        if isinstance(self.data_bytes, Unset):
            data_bytes = UNSET
        else:
            data_bytes = self.data_bytes

        logical_bytes: int | None | Unset
        if isinstance(self.logical_bytes, Unset):
            logical_bytes = UNSET
        else:
            logical_bytes = self.logical_bytes

        index_bytes: int | None | Unset
        if isinstance(self.index_bytes, Unset):
            index_bytes = UNSET
        else:
            index_bytes = self.index_bytes

        warning: None | str | Unset
        if isinstance(self.warning, Unset):
            warning = UNSET
        else:
            warning = self.warning

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Schema": schema,
                "Name": name,
                "CountKind": count_kind,
            }
        )
        if rows is not UNSET:
            field_dict["Rows"] = rows
        if data_bytes is not UNSET:
            field_dict["DataBytes"] = data_bytes
        if logical_bytes is not UNSET:
            field_dict["LogicalBytes"] = logical_bytes
        if index_bytes is not UNSET:
            field_dict["IndexBytes"] = index_bytes
        if warning is not UNSET:
            field_dict["Warning"] = warning

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        schema = d.pop("Schema")

        name = d.pop("Name")

        count_kind = d.pop("CountKind")

        def _parse_rows(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rows = _parse_rows(d.pop("Rows", UNSET))

        def _parse_data_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        data_bytes = _parse_data_bytes(d.pop("DataBytes", UNSET))

        def _parse_logical_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        logical_bytes = _parse_logical_bytes(d.pop("LogicalBytes", UNSET))

        def _parse_index_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        index_bytes = _parse_index_bytes(d.pop("IndexBytes", UNSET))

        def _parse_warning(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        warning = _parse_warning(d.pop("Warning", UNSET))

        storage_table = cls(
            schema=schema,
            name=name,
            count_kind=count_kind,
            rows=rows,
            data_bytes=data_bytes,
            logical_bytes=logical_bytes,
            index_bytes=index_bytes,
            warning=warning,
        )

        storage_table.additional_properties = d
        return storage_table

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
