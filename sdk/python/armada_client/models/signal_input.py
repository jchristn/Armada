from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.signal_type_enum import SignalTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="SignalInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "FromCaptainId",
    "ToCaptainId",
    "Type",
    "Payload",
    "Read",
    "CreatedUtc",
)


@_attrs_define
class SignalInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        from_captain_id (None | str | Unset):
        to_captain_id (None | str | Unset):
        type_ (SignalTypeEnum | Unset):
        payload (None | str | Unset):
        read (bool | Unset):
        created_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    from_captain_id: None | str | Unset = UNSET
    to_captain_id: None | str | Unset = UNSET
    type_: SignalTypeEnum | Unset = UNSET
    payload: None | str | Unset = UNSET
    read: bool | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        from_captain_id: None | str | Unset
        if isinstance(self.from_captain_id, Unset):
            from_captain_id = UNSET
        else:
            from_captain_id = self.from_captain_id

        to_captain_id: None | str | Unset
        if isinstance(self.to_captain_id, Unset):
            to_captain_id = UNSET
        else:
            to_captain_id = self.to_captain_id

        type_: str | Unset = UNSET
        if not isinstance(self.type_, Unset):
            type_ = self.type_.value

        payload: None | str | Unset
        if isinstance(self.payload, Unset):
            payload = UNSET
        else:
            payload = self.payload

        read = self.read

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if from_captain_id is not UNSET:
            field_dict["FromCaptainId"] = from_captain_id
        if to_captain_id is not UNSET:
            field_dict["ToCaptainId"] = to_captain_id
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if payload is not UNSET:
            field_dict["Payload"] = payload
        if read is not UNSET:
            field_dict["Read"] = read
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_from_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_captain_id = _parse_from_captain_id(d.pop("FromCaptainId", UNSET))

        def _parse_to_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_captain_id = _parse_to_captain_id(d.pop("ToCaptainId", UNSET))

        _type_ = d.pop("Type", UNSET)
        type_: SignalTypeEnum | Unset
        if isinstance(_type_, Unset):
            type_ = UNSET
        else:
            type_ = SignalTypeEnum(_type_)

        def _parse_payload(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        payload = _parse_payload(d.pop("Payload", UNSET))

        read = d.pop("Read", UNSET)

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        signal_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            from_captain_id=from_captain_id,
            to_captain_id=to_captain_id,
            type_=type_,
            payload=payload,
            read=read,
            created_utc=created_utc,
        )

        signal_input.additional_properties = d
        return signal_input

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
