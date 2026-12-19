from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxStorageMigrationRequest")

_WIRE_NAMES = camel_names(
    "To",
    "From",
    "DeleteSource",
    "BatchSize",
)


@_attrs_define
class BlackBoxStorageMigrationRequest:
    """
    Attributes:
        to (BlackBoxStorageTargetEnum | None | Unset):
        from_ (BlackBoxStorageTargetEnum | None | Unset):
        delete_source (bool | Unset):
        batch_size (int | Unset):
    """

    to: BlackBoxStorageTargetEnum | None | Unset = UNSET
    from_: BlackBoxStorageTargetEnum | None | Unset = UNSET
    delete_source: bool | Unset = UNSET
    batch_size: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        to: None | str | Unset
        if isinstance(self.to, Unset):
            to = UNSET
        elif isinstance(self.to, BlackBoxStorageTargetEnum):
            to = self.to.value
        else:
            to = self.to

        from_: None | str | Unset
        if isinstance(self.from_, Unset):
            from_ = UNSET
        elif isinstance(self.from_, BlackBoxStorageTargetEnum):
            from_ = self.from_.value
        else:
            from_ = self.from_

        delete_source = self.delete_source

        batch_size = self.batch_size

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if to is not UNSET:
            field_dict["To"] = to
        if from_ is not UNSET:
            field_dict["From"] = from_
        if delete_source is not UNSET:
            field_dict["DeleteSource"] = delete_source
        if batch_size is not UNSET:
            field_dict["BatchSize"] = batch_size

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_to(data: object) -> BlackBoxStorageTargetEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_type_0 = BlackBoxStorageTargetEnum(data)

                return to_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStorageTargetEnum | None | Unset, data)

        to = _parse_to(d.pop("To", UNSET))

        def _parse_from_(data: object) -> BlackBoxStorageTargetEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_type_0 = BlackBoxStorageTargetEnum(data)

                return from_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStorageTargetEnum | None | Unset, data)

        from_ = _parse_from_(d.pop("From", UNSET))

        delete_source = d.pop("DeleteSource", UNSET)

        batch_size = d.pop("BatchSize", UNSET)

        black_box_storage_migration_request = cls(
            to=to,
            from_=from_,
            delete_source=delete_source,
            batch_size=batch_size,
        )

        black_box_storage_migration_request.additional_properties = d
        return black_box_storage_migration_request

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
