from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.fleet_action_target_status_enum import FleetActionTargetStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.fleet_action_run_overrides import FleetActionRunOverrides
    from ..models.fleet_action_run_request_input_values import FleetActionRunRequestInputValues
    from ..models.fleet_action_upsert_request import FleetActionUpsertRequest


T = TypeVar("T", bound="FleetActionRunRequest")

_WIRE_NAMES = camel_names(
    "InputValues",
    "VesselIds",
    "FromRunId",
    "FromTargetStatuses",
    "Concurrency",
    "Overrides",
    "Definition",
)


@_attrs_define
class FleetActionRunRequest:
    """
    Attributes:
        input_values (FleetActionRunRequestInputValues | Unset):
        vessel_ids (list[str] | Unset):
        from_run_id (None | str | Unset):
        from_target_statuses (list[FleetActionTargetStatusEnum] | None | Unset):
        concurrency (int | None | Unset):
        overrides (FleetActionRunOverrides | None | Unset):
        definition (FleetActionUpsertRequest | None | Unset):
    """

    input_values: FleetActionRunRequestInputValues | Unset = UNSET
    vessel_ids: list[str] | Unset = UNSET
    from_run_id: None | str | Unset = UNSET
    from_target_statuses: list[FleetActionTargetStatusEnum] | None | Unset = UNSET
    concurrency: int | None | Unset = UNSET
    overrides: FleetActionRunOverrides | None | Unset = UNSET
    definition: FleetActionUpsertRequest | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.fleet_action_run_overrides import FleetActionRunOverrides  # noqa: PLC0415
        from ..models.fleet_action_upsert_request import FleetActionUpsertRequest  # noqa: PLC0415

        input_values: dict[str, Any] | Unset = UNSET
        if not isinstance(self.input_values, Unset):
            input_values = self.input_values.to_dict()

        vessel_ids: list[str] | Unset = UNSET
        if not isinstance(self.vessel_ids, Unset):
            vessel_ids = self.vessel_ids

        from_run_id: None | str | Unset
        if isinstance(self.from_run_id, Unset):
            from_run_id = UNSET
        else:
            from_run_id = self.from_run_id

        from_target_statuses: list[str] | None | Unset
        if isinstance(self.from_target_statuses, Unset):
            from_target_statuses = UNSET
        elif isinstance(self.from_target_statuses, list):
            from_target_statuses = []
            for from_target_statuses_type_0_item_data in self.from_target_statuses:
                from_target_statuses_type_0_item = from_target_statuses_type_0_item_data.value
                from_target_statuses.append(from_target_statuses_type_0_item)

        else:
            from_target_statuses = self.from_target_statuses

        concurrency: int | None | Unset
        if isinstance(self.concurrency, Unset):
            concurrency = UNSET
        else:
            concurrency = self.concurrency

        overrides: dict[str, Any] | None | Unset
        if isinstance(self.overrides, Unset):
            overrides = UNSET
        elif isinstance(self.overrides, FleetActionRunOverrides):
            overrides = self.overrides.to_dict()
        else:
            overrides = self.overrides

        definition: dict[str, Any] | None | Unset
        if isinstance(self.definition, Unset):
            definition = UNSET
        elif isinstance(self.definition, FleetActionUpsertRequest):
            definition = self.definition.to_dict()
        else:
            definition = self.definition

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if input_values is not UNSET:
            field_dict["InputValues"] = input_values
        if vessel_ids is not UNSET:
            field_dict["VesselIds"] = vessel_ids
        if from_run_id is not UNSET:
            field_dict["FromRunId"] = from_run_id
        if from_target_statuses is not UNSET:
            field_dict["FromTargetStatuses"] = from_target_statuses
        if concurrency is not UNSET:
            field_dict["Concurrency"] = concurrency
        if overrides is not UNSET:
            field_dict["Overrides"] = overrides
        if definition is not UNSET:
            field_dict["Definition"] = definition

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet_action_run_overrides import FleetActionRunOverrides  # noqa: PLC0415
        from ..models.fleet_action_run_request_input_values import FleetActionRunRequestInputValues  # noqa: PLC0415
        from ..models.fleet_action_upsert_request import FleetActionUpsertRequest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _input_values = d.pop("InputValues", UNSET)
        input_values: FleetActionRunRequestInputValues | Unset
        if isinstance(_input_values, Unset):
            input_values = UNSET
        else:
            input_values = FleetActionRunRequestInputValues.from_dict(_input_values)

        vessel_ids = cast(list[str], d.pop("VesselIds", UNSET))

        def _parse_from_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_run_id = _parse_from_run_id(d.pop("FromRunId", UNSET))

        def _parse_from_target_statuses(data: object) -> list[FleetActionTargetStatusEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                from_target_statuses_type_0 = []
                _from_target_statuses_type_0 = data
                for from_target_statuses_type_0_item_data in _from_target_statuses_type_0:
                    from_target_statuses_type_0_item = FleetActionTargetStatusEnum(
                        from_target_statuses_type_0_item_data
                    )

                    from_target_statuses_type_0.append(from_target_statuses_type_0_item)

                return from_target_statuses_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[FleetActionTargetStatusEnum] | None | Unset, data)

        from_target_statuses = _parse_from_target_statuses(d.pop("FromTargetStatuses", UNSET))

        def _parse_concurrency(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        concurrency = _parse_concurrency(d.pop("Concurrency", UNSET))

        def _parse_overrides(data: object) -> FleetActionRunOverrides | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                overrides_type_0 = FleetActionRunOverrides.from_dict(data)

                return overrides_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FleetActionRunOverrides | None | Unset, data)

        overrides = _parse_overrides(d.pop("Overrides", UNSET))

        def _parse_definition(data: object) -> FleetActionUpsertRequest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                definition_type_0 = FleetActionUpsertRequest.from_dict(data)

                return definition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FleetActionUpsertRequest | None | Unset, data)

        definition = _parse_definition(d.pop("Definition", UNSET))

        fleet_action_run_request = cls(
            input_values=input_values,
            vessel_ids=vessel_ids,
            from_run_id=from_run_id,
            from_target_statuses=from_target_statuses,
            concurrency=concurrency,
            overrides=overrides,
            definition=definition,
        )

        fleet_action_run_request.additional_properties = d
        return fleet_action_run_request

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
