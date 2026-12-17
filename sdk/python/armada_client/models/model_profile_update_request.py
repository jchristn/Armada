from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_profile_capabilities_input import ModelProfileCapabilitiesInput
    from ..models.model_profile_recovery_input import ModelProfileRecoveryInput
    from ..models.model_profile_rendering_input import ModelProfileRenderingInput
    from ..models.model_profile_tiering_input import ModelProfileTieringInput
    from ..models.model_profile_timeouts_input import ModelProfileTimeoutsInput


T = TypeVar("T", bound="ModelProfileUpdateRequest")

_WIRE_NAMES = camel_names(
    "Capabilities",
    "Rendering",
    "Recovery",
    "Timeouts",
    "Tiering",
    "Notes",
)


@_attrs_define
class ModelProfileUpdateRequest:
    """
    Attributes:
        capabilities (ModelProfileCapabilitiesInput | None | Unset):
        rendering (ModelProfileRenderingInput | None | Unset):
        recovery (ModelProfileRecoveryInput | None | Unset):
        timeouts (ModelProfileTimeoutsInput | None | Unset):
        tiering (ModelProfileTieringInput | None | Unset):
        notes (None | str | Unset):
    """

    capabilities: ModelProfileCapabilitiesInput | None | Unset = UNSET
    rendering: ModelProfileRenderingInput | None | Unset = UNSET
    recovery: ModelProfileRecoveryInput | None | Unset = UNSET
    timeouts: ModelProfileTimeoutsInput | None | Unset = UNSET
    tiering: ModelProfileTieringInput | None | Unset = UNSET
    notes: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.model_profile_capabilities_input import ModelProfileCapabilitiesInput  # noqa: PLC0415
        from ..models.model_profile_recovery_input import ModelProfileRecoveryInput  # noqa: PLC0415
        from ..models.model_profile_rendering_input import ModelProfileRenderingInput  # noqa: PLC0415
        from ..models.model_profile_tiering_input import ModelProfileTieringInput  # noqa: PLC0415
        from ..models.model_profile_timeouts_input import ModelProfileTimeoutsInput  # noqa: PLC0415

        capabilities: dict[str, Any] | None | Unset
        if isinstance(self.capabilities, Unset):
            capabilities = UNSET
        elif isinstance(self.capabilities, ModelProfileCapabilitiesInput):
            capabilities = self.capabilities.to_dict()
        else:
            capabilities = self.capabilities

        rendering: dict[str, Any] | None | Unset
        if isinstance(self.rendering, Unset):
            rendering = UNSET
        elif isinstance(self.rendering, ModelProfileRenderingInput):
            rendering = self.rendering.to_dict()
        else:
            rendering = self.rendering

        recovery: dict[str, Any] | None | Unset
        if isinstance(self.recovery, Unset):
            recovery = UNSET
        elif isinstance(self.recovery, ModelProfileRecoveryInput):
            recovery = self.recovery.to_dict()
        else:
            recovery = self.recovery

        timeouts: dict[str, Any] | None | Unset
        if isinstance(self.timeouts, Unset):
            timeouts = UNSET
        elif isinstance(self.timeouts, ModelProfileTimeoutsInput):
            timeouts = self.timeouts.to_dict()
        else:
            timeouts = self.timeouts

        tiering: dict[str, Any] | None | Unset
        if isinstance(self.tiering, Unset):
            tiering = UNSET
        elif isinstance(self.tiering, ModelProfileTieringInput):
            tiering = self.tiering.to_dict()
        else:
            tiering = self.tiering

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if capabilities is not UNSET:
            field_dict["Capabilities"] = capabilities
        if rendering is not UNSET:
            field_dict["Rendering"] = rendering
        if recovery is not UNSET:
            field_dict["Recovery"] = recovery
        if timeouts is not UNSET:
            field_dict["Timeouts"] = timeouts
        if tiering is not UNSET:
            field_dict["Tiering"] = tiering
        if notes is not UNSET:
            field_dict["Notes"] = notes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_profile_capabilities_input import ModelProfileCapabilitiesInput  # noqa: PLC0415
        from ..models.model_profile_recovery_input import ModelProfileRecoveryInput  # noqa: PLC0415
        from ..models.model_profile_rendering_input import ModelProfileRenderingInput  # noqa: PLC0415
        from ..models.model_profile_tiering_input import ModelProfileTieringInput  # noqa: PLC0415
        from ..models.model_profile_timeouts_input import ModelProfileTimeoutsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_capabilities(data: object) -> ModelProfileCapabilitiesInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                capabilities_type_0 = ModelProfileCapabilitiesInput.from_dict(data)

                return capabilities_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileCapabilitiesInput | None | Unset, data)

        capabilities = _parse_capabilities(d.pop("Capabilities", UNSET))

        def _parse_rendering(data: object) -> ModelProfileRenderingInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                rendering_type_0 = ModelProfileRenderingInput.from_dict(data)

                return rendering_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileRenderingInput | None | Unset, data)

        rendering = _parse_rendering(d.pop("Rendering", UNSET))

        def _parse_recovery(data: object) -> ModelProfileRecoveryInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                recovery_type_0 = ModelProfileRecoveryInput.from_dict(data)

                return recovery_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileRecoveryInput | None | Unset, data)

        recovery = _parse_recovery(d.pop("Recovery", UNSET))

        def _parse_timeouts(data: object) -> ModelProfileTimeoutsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                timeouts_type_0 = ModelProfileTimeoutsInput.from_dict(data)

                return timeouts_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileTimeoutsInput | None | Unset, data)

        timeouts = _parse_timeouts(d.pop("Timeouts", UNSET))

        def _parse_tiering(data: object) -> ModelProfileTieringInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                tiering_type_0 = ModelProfileTieringInput.from_dict(data)

                return tiering_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileTieringInput | None | Unset, data)

        tiering = _parse_tiering(d.pop("Tiering", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        model_profile_update_request = cls(
            capabilities=capabilities,
            rendering=rendering,
            recovery=recovery,
            timeouts=timeouts,
            tiering=tiering,
            notes=notes,
        )

        model_profile_update_request.additional_properties = d
        return model_profile_update_request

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
