from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.request_history_detail import RequestHistoryDetail
    from ..models.request_history_entry import RequestHistoryEntry


T = TypeVar("T", bound="RequestHistoryRecord")

_WIRE_NAMES = camel_names(
    "Entry",
    "Detail",
)


@_attrs_define
class RequestHistoryRecord:
    """
    Attributes:
        entry (RequestHistoryEntry):
        detail (None | RequestHistoryDetail | Unset):
    """

    entry: RequestHistoryEntry
    detail: None | RequestHistoryDetail | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.request_history_detail import RequestHistoryDetail  # noqa: PLC0415

        entry = self.entry.to_dict()

        detail: dict[str, Any] | None | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        elif isinstance(self.detail, RequestHistoryDetail):
            detail = self.detail.to_dict()
        else:
            detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Entry": entry,
            }
        )
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.request_history_detail import RequestHistoryDetail  # noqa: PLC0415
        from ..models.request_history_entry import RequestHistoryEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        entry = RequestHistoryEntry.from_dict(d.pop("Entry"))

        def _parse_detail(data: object) -> None | RequestHistoryDetail | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                detail_type_0 = RequestHistoryDetail.from_dict(data)

                return detail_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RequestHistoryDetail | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        request_history_record = cls(
            entry=entry,
            detail=detail,
        )

        request_history_record.additional_properties = d
        return request_history_record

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
