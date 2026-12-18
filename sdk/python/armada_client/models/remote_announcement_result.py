from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RemoteAnnouncementResult")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Accepted",
    "ExpiresUtc",
)


@_attrs_define
class RemoteAnnouncementResult:
    """
    Attributes:
        employee_id (str):
        accepted (bool):
        expires_utc (datetime.datetime):
    """

    employee_id: str
    accepted: bool
    expires_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        accepted = self.accepted

        expires_utc = utc_text(self.expires_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Accepted": accepted,
                "ExpiresUtc": expires_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        accepted = d.pop("Accepted")

        expires_utc = datetime.datetime.fromisoformat(d.pop("ExpiresUtc"))

        remote_announcement_result = cls(
            employee_id=employee_id,
            accepted=accepted,
            expires_utc=expires_utc,
        )

        remote_announcement_result.additional_properties = d
        return remote_announcement_result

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
